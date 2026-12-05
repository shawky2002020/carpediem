import { execFileSync } from 'node:child_process';
import { access, writeFile } from 'node:fs/promises';
import { join, resolve } from 'node:path';

const output = resolve(process.env.CARPEDIEM_WALKTHROUGH_DIR ?? 'artifacts/app-walkthrough');
const chapters = [
  ['Getting started', [
    ['welcome', 'Welcome to Carpediem'], ['sign-in', 'Sign in'], ['register', 'Register as a Leader'],
    ['access-denied', 'Access by role'],
  ]],
  ['Planning and governance', [
    ['workspace', 'Administrator workspace'], ['operations', 'Operational dashboard and filters'],
    ['drafts', 'Draft events'], ['draft-create', 'Create a draft'], ['draft-edit', 'Edit and publish a draft'],
    ['appoint', 'Appoint a Chief Leader'], ['reschedule', 'Reschedule an event'], ['complete', 'Close out an event'],
    ['cancel', 'Cancel an event'], ['accounts', 'Search and filter the account directory'], ['account-detail', 'Account roles and activity'],
  ]],
  ['Leading an event', [
    ['workspace-chief', 'Chief Leader workspace'], ['appointments', 'Pending appointments'], ['appointment', 'Respond to an appointment'],
    ['team', 'Select the team'], ['leader-history', 'Review a Leader’s history'], ['replacement', 'Assign a replacement'],
    ['attendance', 'Record attendance'],
  ]],
  ['Taking part', [
    ['workspace-leader', 'Leader workspace'], ['inbox', 'Notifications'], ['availability', 'Declare availability'],
    ['assignment', 'Review an assignment'], ['profile', 'Participation history'],
  ]],
  ['Feedback and incident review', [
    ['event-feedback', 'Give event feedback'], ['event-incidents', 'Report an incident'],
    ['feedback-review', 'Review feedback'], ['incident-review', 'Review an incident'],
  ]],
  ['Interface patterns', [['design-lab', 'Buttons, text links and feedback']]],
];
const escape = value => value.replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;');
const media = join(output, 'dashboard-states.webm');
const clipDuration = Number(execFileSync('ffprobe', [
  '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', media,
], { encoding: 'utf-8' }).trim());
if (!Number.isFinite(clipDuration) || clipDuration < 1) throw new Error('Dashboard recording has no usable duration');

const runtime = join(output, 'gsap.min.js');
await access(runtime);
const shots = [];
for (const [chapter, screens] of chapters) {
  for (const [id, label] of screens) {
    const image = `screens/${id}-1440.png`;
    await access(join(output, image));
    shots.push({ id, chapter, label, image, seconds: 2.85 });
    if (id === 'operations') shots.push({
      id: 'live-states', chapter: 'Live mobile demonstration', label: 'Loading, empty, and content',
      seconds: Math.floor(clipDuration * 10) / 10,
    });
  }
}

const overlap = .25;
let time = 0;
const timeline = shots.map((shot, index) => {
  const result = { ...shot, start: Number(time.toFixed(2)), track: index * 2 + 1 };
  time += shot.seconds - (index === shots.length - 1 ? 0 : overlap);
  return result;
});
const sections = timeline.map(({ id, chapter, label, image, start, track, seconds }) => `
    <section id="scene-${id}" class="clip scene" data-start="${start}" data-duration="${seconds}" data-track-index="${track}">
      <div class="scene-body">
        <header><p>${escape(chapter)}</p><h1>${escape(label)}</h1></header>
        ${image
          ? `<img class="screen" src="${image}" alt="${escape(label)}">`
          : `<div class="live-layout">
               <div class="live-copy"><h2>From first load to the right view</h2><ol>
                 <li>Filters stay visible while the queue loads.</li>
                 <li>The empty queue explains what to do next.</li>
                 <li>Refresh brings events into the same results area.</li>
                 <li>Clear a filter to return to the full queue.</li>
               </ol></div>
             </div>`}
      </div>
    </section>`).join('');
const live = timeline.find(shot => shot.id === 'live-states');

await writeFile(join(output, 'index.html'), `<!doctype html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=1280,height=900">
<title>Carpediem full app walkthrough</title><script src="gsap.min.js"></script>
<style>
  *{box-sizing:border-box} body{margin:0;background:#152b24;color:#f8f7f2;font-family:"Segoe UI",sans-serif}
  #walkthrough{position:relative;width:1280px;height:900px;overflow:hidden}
  .scene{position:absolute;inset:0}.scene-body{width:1280px;height:900px;background:#152b24;padding:24px 34px}
  header{display:flex;flex-direction:column;gap:4px;margin-bottom:14px}
  header p{margin:0;color:#ffd488;font-size:19px;font-weight:600}
  h1{margin:0;font-size:39px;font-weight:650;letter-spacing:-.025em;line-height:1.06}
  .screen{display:block;margin-inline:auto;width:1152px;height:768px;object-fit:contain;border-radius:10px}
  .live-layout{display:grid;grid-template-columns:602px 330px;gap:68px;align-items:center;width:1000px;height:714px;margin:16px auto 0}
  #phone-viewport{position:absolute;left:810px;top:110px;width:330px;height:714px;pointer-events:none;z-index:${live.track + 1}}
  .phone{width:330px;height:714px;border:1px solid #b7c9bd;border-radius:18px;background:#f8f7f2}
  .live-copy h2{font-size:43px;letter-spacing:-.035em;line-height:1.08;margin:0 0 24px}
  .live-copy ol{padding-inline-start:28px;font-size:22px;line-height:1.45;color:#f8f7f2}
  .live-copy li{margin-block-end:13px;padding-inline-start:6px}
</style></head><body>
<div id="walkthrough" data-composition-id="carpediem" data-start="0" data-width="1280" data-height="900" data-duration="${time.toFixed(2)}">
${sections}
<div id="phone-viewport">
  <video id="dashboard-recording" class="clip phone" data-start="${live.start}" data-duration="${live.seconds}"
    data-track-index="${live.track + 1}" src="dashboard-states.webm" muted playsinline></video>
</div>
</div>
<script>
  window.__timelines = window.__timelines || {};
  const timeline = gsap.timeline({ paused: true });
  ${timeline.slice(1).map(({ id, start }) => `timeline.fromTo('#scene-${id} .scene-body',{opacity:0},{opacity:1,ease:'power1.out',duration:${overlap},immediateRender:false},${start});`).join('\n  ')}
  timeline.fromTo('#phone-viewport',{opacity:0},{opacity:1,ease:'power1.out',duration:${overlap},immediateRender:false},${live.start});
  timeline.to('#phone-viewport',{opacity:0,duration:${overlap}},${(live.start + live.seconds - overlap).toFixed(2)});
  window.__timelines.carpediem = timeline;
</script></body></html>`);

const chapterLinks = timeline.map(({ start, label, image }) =>
  `<li><button type="button" data-time="${start}">${escape(label)}</button>${image ? ` <a href="${image}">Screen</a>` : ''}</li>`,
).join('');
await writeFile(join(output, 'watch.html'), `<!doctype html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Watch the Carpediem walkthrough</title><style>
body{margin:0;background:#f8f7f2;color:#152b24;font:1rem/1.55 system-ui}main{max-width:70rem;margin:auto;padding:1.25rem}
h1{line-height:1.1}video{width:100%;background:#152b24;border-radius:.75rem}a,button{color:#225c46}
ol{padding-left:1.4rem;columns:2}li{break-inside:avoid}button{cursor:pointer;font:inherit;text-align:left;background:transparent;border:0;text-decoration:underline;padding:.4rem}
@media(max-width:40rem){ol{columns:1}}
</style></head><body><main><h1>Carpediem walkthrough</h1>
<p>Follow the Administrator, Chief Leader, and Leader workflows. Use the chapter list to jump to a screen or open its full-size capture.</p>
<video id="tour" controls playsinline preload="metadata" src="carpediem-walkthrough.mp4"></video>
<h2>Screens and chapters</h2><ol>${chapterLinks}</ol>
<script>const video=document.querySelector('#tour');document.querySelectorAll('button[data-time]').forEach(button=>button.addEventListener('click',()=>{video.currentTime=Number(button.dataset.time)+.15;video.play().catch(()=>{});video.focus();}));</script>
</main></body></html>`);
console.log(`Assembled ${shots.length} shots and ${time.toFixed(2)} seconds.`);
