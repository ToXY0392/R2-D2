// Génère local/index.html depuis l'appli publiée (../index.html) en remplaçant le cerveau et la dictée
// de claude.ai par LM Studio (via server.js) et la reconnaissance vocale de Chrome.
const fs = require('fs'), path = require('path');
const src = fs.readFileSync(path.join(__dirname, '..', 'index.html'), 'utf8');
const anchor = "const use=n=>window.claude?claude.use(n):Promise.resolve(null);";
if (!src.includes(anchor)) throw new Error('Ancre introuvable dans index.html');

const shim = `window.R2LOCAL=true;
const use=n=>Promise.resolve(n==='sample'?localSample:n==='dictation'?localDictation():null);
// Cerveau local : LM Studio via server.js (streaming texte brut).
async function localSample(msgs,opt={}){
 const r=await fetch('/chat',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({messages:msgs})});
 if(!r.ok||!r.body)throw {code:'upstream_error'};
 const rd=r.body.getReader(),dec=new TextDecoder();let text='';
 for(;;){const {done,value}=await rd.read();if(done)break;text+=dec.decode(value,{stream:true});
  const k=text.indexOf('\\u0000ERREUR:');if(k>=0){console.error(text.slice(k+8));throw {code:'upstream_error'}}
  opt.onText&&opt.onText({text})}
 return {text};
}
// Dictée locale : reconnaissance vocale de Chrome, même interface que la capacité claude.ai.
function localDictation(){
 const SR=window.SpeechRecognition||window.webkitSpeechRecognition;if(!SR)return null;
 const h={partial:[],final:[],state:[]};let rec=null,stopRes=null,want=false,lang='fr-FR';
 const emit=(k,v)=>h[k].forEach(f=>f(v));
 return {
  start(o={}){return new Promise((ok,ko)=>{
   lang=o.language==='fr'?'fr-FR':(o.language||'fr-FR');want=true;
   emit('state',{state:'starting'});
   // Edge coupe tout seul à la moindre pause : on relance tant que l'appli n'a pas demandé l'arrêt
   const open=first=>{rec=new SR();rec.lang=lang;rec.continuous=true;rec.interimResults=true;rec.maxAlternatives=1;
   rec.onstart=()=>{if(first){emit('state',{state:'listening'});ok()}};
   rec.onresult=e=>{let p='';for(let i=e.resultIndex;i<e.results.length;i++){const r=e.results[i];if(r.isFinal)emit('final',{text:' '+r[0].transcript.trim()});else p+=r[0].transcript}emit('partial',{text:p})};
   rec.onerror=e=>{const c=e.error==='not-allowed'?'not_granted':'upstream_error';if(e.error!=='no-speech'&&e.error!=='aborted'){want=false;ko({code:c,message:e.error})}};
   rec.onend=()=>{if(want){try{open(false);return}catch(e){}}rec=null;want=false;emit('state',{state:'idle',reason:'stopped'});stopRes&&stopRes();stopRes=null};
   try{rec.start()}catch(err){want=false;if(first)ko({code:'upstream_error',message:String(err)});else{rec=null;emit('state',{state:'idle',reason:'stopped'})}}};
   open(true);
  })},
  stop(){return new Promise(r=>{want=false;if(!rec)return r();stopRes=r;rec.stop()})},
  active(){return !!rec},
  onPartial(f){h.partial.push(f)},onFinal(f){h.final.push(f)},onState(f){h.state.push(f)}
 };
}`;

let out = src.replace(anchor, shim)
  .replace("Micro indisponible ici : ouvre la page dans Chrome, Edge ou l’appli Claude.", "Micro indisponible : ouvre http://localhost:8787 dans Chrome ou Edge.")
  .replace("Le cerveau de R2 n'est pas disponible dans cette vue.", "LM Studio injoignable : lance le serveur (lancer-r2.ps1).");
fs.writeFileSync(path.join(__dirname, 'index.html'), out);
console.log('local/index.html généré');
