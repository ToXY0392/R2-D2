// Fake LM Studio server for tests: /v1/models, streaming /v1/chat/completions, /quit.
const http = require('http');
const srv = http.createServer(async (req, res) => {
  if (req.url === '/quit') { res.end('bye'); return srv.close(() => process.exit(0)); }
  if (req.url === '/v1/models') { res.writeHead(200, { 'Content-Type': 'application/json' }); return res.end(JSON.stringify({ data: [{ id: 'ministral-3-14b' }] })); }
  for await (const _ of req);
  res.writeHead(200, { 'Content-Type': 'text/event-stream' });
  res.write('data: ' + JSON.stringify({ choices: [{ delta: { content: 'HUMEUR: joie\nDe retour !' } }] }) + '\n\n');
  res.end('data: [DONE]\n\n');
});
srv.listen(+process.env.FAKE_LMS_PORT, '127.0.0.1');
