const fs = require('fs/promises');
const path = require('path');
const { unzipSync, strFromU8 } = require('fflate');
const { XMLParser } = require('fast-xml-parser');

const MAX_OUTPUT_CHARS = 200000;
const xmlParser = new XMLParser({ ignoreAttributes: false, attributeNamePrefix: '@_', textNodeName: '#text', parseTagValue: false });
const asArray = value => value == null ? [] : Array.isArray(value) ? value : [value];
const textValue = value => typeof value === 'string' ? value : value && typeof value['#text'] === 'string' ? value['#text'] : '';

async function extract(file, format) {
  if (format === '.pdf') {
    const { getDocument } = await import('pdfjs-dist/legacy/build/pdf.mjs');
    const loadingTask = getDocument({
      data: new Uint8Array(await fs.readFile(file)),
      standardFontDataUrl: path.resolve(path.dirname(require.resolve('pdfjs-dist/legacy/build/pdf.mjs')), '../../standard_fonts').replace(/\\/g, '/') + '/',
      stopAtErrors: true
    });
    const pdf = await loadingTask.promise;
    const parts = []; let chars = 0;
    for (let pageNumber = 1; pageNumber <= pdf.numPages; pageNumber++) {
      const page = await pdf.getPage(pageNumber);
      const content = await page.getTextContent();
      for (const item of content.items) {
        if (typeof item.str === 'string' && item.str && chars < MAX_OUTPUT_CHARS) {
          const text = item.str.slice(0, MAX_OUTPUT_CHARS - chars);
          parts.push(text); chars += text.length;
        }
        if (chars >= MAX_OUTPUT_CHARS) break;
      }
      if (chars >= MAX_OUTPUT_CHARS) break;
    }
    await loadingTask.destroy();
    return parts.join(' ');
  }
  if (format === '.docx') {
    const mammoth = require('mammoth');
    const result = await mammoth.extractRawText({ path: file });
    return result.value;
  }
  if (format === '.xlsx') {
    const archive = unzipSync(await fs.readFile(file));
    const readXml = name => {
      if (!archive[name]) throw new Error('Le tableur est incomplet.');
      return xmlParser.parse(strFromU8(archive[name]));
    };
    const workbook = readXml('xl/workbook.xml').workbook;
    const relationships = asArray(readXml('xl/_rels/workbook.xml.rels').Relationships.Relationship);
    const shared = archive['xl/sharedStrings.xml']
      ? asArray(xmlParser.parse(strFromU8(archive['xl/sharedStrings.xml'])).sst.si).map(item =>
        item.t ? textValue(item.t) : asArray(item.r).map(run => textValue(run.t)).join(''))
      : [];
    const parts = []; let chars = 0;
    const append = text => {
      if (chars >= MAX_OUTPUT_CHARS) return;
      const value = String(text).slice(0, MAX_OUTPUT_CHARS - chars);
      parts.push(value); chars += value.length;
    };
    for (const sheet of asArray(workbook.sheets && workbook.sheets.sheet)) {
      const relation = relationships.find(item => item['@_Id'] === sheet['@_r:id']);
      if (!relation) continue;
      const target = relation['@_Target'].replace(/^\/+/, '');
      const sheetPath = target.startsWith('xl/') ? target : path.posix.join('xl', target);
      const data = readXml(sheetPath).worksheet.sheetData;
      append('Feuille : ' + sheet['@_name'] + '\n');
      for (const row of asArray(data && data.row)) {
        const values = asArray(row.c).map(cell => {
          if (cell['@_t'] === 's') return shared[Number(textValue(cell.v))] || '';
          if (cell['@_t'] === 'inlineStr') return cell.is && cell.is.t ? textValue(cell.is.t) : '';
          return textValue(cell.v);
        });
        if (values.length) append(values.join('\t') + '\n');
        if (chars >= MAX_OUTPUT_CHARS) break;
      }
    }
    return parts.join('\n');
  }
  throw new Error('Format non pris en charge.');
}

async function main() {
  let input = '';
  for await (const chunk of process.stdin) input += chunk;
  const { file, format } = JSON.parse(input);
  if (path.extname(file).toLowerCase() !== format) throw new Error('Extension du document invalide.');
  const text = (await extract(file, format)).slice(0, MAX_OUTPUT_CHARS);
  process.stdout.write(JSON.stringify({ text }));
}

main().catch(error => {
  process.stderr.write(error.message);
  process.exitCode = 1;
});
