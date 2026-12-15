// HUD styles, injected by hud.js (index.html/style.css belong to main).
export const HUD_CSS = `
#hud .fx { position:absolute; inset:0; opacity:0; pointer-events:none; }
.fx-damage { background: radial-gradient(ellipse at center, rgba(120,0,0,0) 45%, rgba(150,10,5,.55) 80%, rgba(90,0,0,.85) 100%); }
.fx-lowhp { background: radial-gradient(ellipse at center, rgba(0,0,0,0) 55%, rgba(110,5,5,.5) 100%); }
.fx-frost { background: radial-gradient(ellipse at center, rgba(170,210,255,0) 45%, rgba(150,190,235,.3) 72%, rgba(205,228,255,.7) 92%, rgba(240,248,255,.9) 100%); }
.fx-tired { background: radial-gradient(ellipse at center, rgba(0,0,0,0) 30%, rgba(0,0,0,.65) 80%, rgba(0,0,0,.92) 100%); }
.fx-wet { background: linear-gradient(180deg, rgba(60,80,95,.0) 60%, rgba(40,60,75,.35) 100%); }
.fx-sleep { background:#000; display:flex; align-items:center; justify-content:center; }
.fx-sleep .sleep-text { color:#bfae8a; font-style:italic; font-size:20px; letter-spacing:1px; }

.hud-status { position:absolute; left:22px; bottom:22px; display:flex; flex-direction:column; gap:3px; font-size:13px; }
.hud-status .srow { display:flex; align-items:center; gap:7px; opacity:.32; transition:opacity .8s; text-shadow:0 1px 2px #000, 0 0 6px rgba(0,0,0,.6); }
.hud-status .srow.on { opacity:.95; }
.hud-status .sicon { width:16px; text-align:center; color:#e9d6a8; font-size:14px; }
.hud-status .slabel { width:58px; color:#eadfc6; font-variant:small-caps; letter-spacing:.5px; }
.hud-status .sbar { position:relative; width:96px; height:5px; background:rgba(20,14,8,.55); border:1px solid rgba(230,210,170,.35); border-radius:1px; overflow:hidden; }
.hud-status .sbar i { position:absolute; left:0; top:0; bottom:0; background:linear-gradient(90deg,#b98d4d,#e8cf94); transition:width .4s; }
.hud-status .strend { width:14px; font-size:11px; color:#e8cf94; }
.hud-status .srow.down .strend { color:#e0866a; }
.hud-status .srow.up .strend { color:#a9d08a; }
.hud-status .srow.crit { opacity:1; }
.hud-status .srow.crit .sbar i { background:linear-gradient(90deg,#8e1f14,#d0533a); }
.hud-status .srow.crit .slabel { color:#ffb49a; animation: hudpulse 1.2s ease-in-out infinite; }
.hud-status.dead { display:none; }
@keyframes hudpulse { 50% { opacity:.45; } }

.hud-compass { position:absolute; top:14px; left:50%; width:420px; height:30px; margin-left:-210px; overflow:hidden;
  -webkit-mask-image: linear-gradient(90deg, transparent, #000 22%, #000 78%, transparent); mask-image: linear-gradient(90deg, transparent, #000 22%, #000 78%, transparent); }
.hud-compass .cstrip { position:absolute; left:210px; top:0; height:30px; will-change:transform; }
.hud-compass .ct { position:absolute; top:6px; width:1px; height:6px; background:rgba(240,228,200,.55); }
.hud-compass .cl { position:absolute; top:2px; transform:translateX(-50%); font-size:12px; color:rgba(240,228,200,.75); text-shadow:0 1px 2px #000; }
.hud-compass .cl.major { font-size:15px; color:#f3e3bd; font-weight:bold; }
.hud-compass .cmark { position:absolute; left:50%; top:20px; margin-left:-4px; border:4px solid transparent; border-bottom-color:#e6c27a; }

.hud-time { position:absolute; top:14px; right:20px; display:flex; gap:10px; align-items:center; text-align:right; text-shadow:0 1px 3px #000; }
.hud-time .tglyph { font-size:26px; color:#f4cf73; line-height:1; }
.hud-time .tglyph.moon { color:#c9d4e6; }
.hud-time .tlabel { font-size:15px; color:#f1e5c9; }
.hud-time .tweather { font-size:13px; color:#d8c9a6; font-style:italic; }
.hud-time small { font-size:10px; opacity:.7; font-style:normal; }

.hud-rifle { position:absolute; right:22px; bottom:22px; text-align:right; text-shadow:0 1px 3px #000; opacity:.8; }
.hud-rifle .rstate { font-size:14px; color:#efe1bf; display:flex; align-items:center; gap:7px; justify-content:flex-end; }
.hud-rifle .rname { font-variant:small-caps; letter-spacing:1px; color:#c9b58c; }
.hud-rifle .rdot { width:7px; height:7px; border-radius:50%; border:1px solid #c9b58c; }
.hud-rifle .rdot.on { background:#e6b85a; border-color:#e6b85a; box-shadow:0 0 4px #e6b85a; }
.hud-rifle .rammo { font-size:12px; color:#cdbd9c; margin-top:2px; }

.hud-hint { position:absolute; top:58px; left:50%; transform:translateX(-50%); max-width:560px; text-align:center; font-style:italic; font-size:15px;
  color:#3b2a16; background:linear-gradient(180deg,#e8d7b0,#d9c294); border:1px solid #8a6a3c; padding:7px 16px; border-radius:2px;
  box-shadow:0 3px 12px rgba(0,0,0,.45); opacity:0; transition:opacity .8s; }
.hud-hint.show { opacity:.93; }

#panel.pack { background: linear-gradient(180deg, #e9dab6 0%, #dcc79c 100%); color:#2f2213; border:2px solid #6b4a24;
  box-shadow: 0 0 0 4px #3b2a17, 0 14px 50px rgba(0,0,0,.7), inset 0 0 60px rgba(120,80,30,.35); padding:16px 20px; font-size:14px; user-select:none; }
#panel.pack h2 { margin:0; font-variant:small-caps; letter-spacing:2px; font-size:26px; color:#3a2612; }
#panel.pack h3 { margin:10px 0 6px; font-variant:small-caps; letter-spacing:1px; font-size:17px; color:#4a3118; border-bottom:1px solid rgba(90,60,25,.4); }
#panel.pack .ph { display:flex; align-items:baseline; gap:14px; border-bottom:2px solid rgba(90,60,25,.5); padding-bottom:6px; }
#panel.pack .pw { color:#6a4c2a; font-style:italic; }
#panel.pack .pclose { margin:0 0 0 auto; font-size:13px; padding:4px 12px; }
#panel.pack .pcols { display:flex; gap:18px; margin-top:10px; }
#panel.pack .pitems { flex: 1.35; }
#panel.pack .pside { flex: 1; }
#panel.pack .grid { display:grid; grid-template-columns: repeat(2, 1fr); gap:6px; }
#panel.pack .cell { display:grid; grid-template-columns: 26px 1fr auto; grid-template-rows:auto auto; align-items:center; gap:0 6px;
  background:rgba(255,248,230,.45); border:1px solid rgba(100,70,35,.35); padding:5px 7px; border-radius:2px; min-height:46px; }
#panel.pack .cell .ic { grid-row: 1 / span 2; font-size:20px; text-align:center; color:#5a3a18; }
#panel.pack .cell .nm { font-weight:bold; font-size:13px; line-height:1.15; }
#panel.pack .cell .nm .sub { display:block; font-weight:normal; font-style:italic; font-size:11px; color:#6a4c2a; }
#panel.pack .cell .ct { font-size:13px; color:#3a2612; }
#panel.pack .cell .wt { font-size:11px; color:#7a5c38; }
#panel.pack .cell button { grid-column:3; grid-row:2; justify-self:end; }
#panel.pack button { font-size:12px; padding:3px 10px; margin:0; background:#6e4520; color:#f8ecd0; border:1px solid #3f2710; border-radius:2px; }
#panel.pack button:hover:not(:disabled) { background:#87572a; }
#panel.pack button:disabled { background:#a99878; color:#e5dcc6; border-color:#8a7a5c; }
#panel.pack .cond { font-size:13px; line-height:1.5; }
#panel.pack .cond b { color:#3a2612; }
#panel.pack .bad { color:#8e1f14; font-weight:bold; }
#panel.pack .recipe { border:1px solid rgba(100,70,35,.35); background:rgba(255,248,230,.35); padding:6px 8px; margin-bottom:6px; border-radius:2px; }
#panel.pack .recipe.cant { opacity:.7; }
#panel.pack .recipe .rh { display:flex; justify-content:space-between; align-items:center; }
#panel.pack .recipe .rq { font-size:12px; margin-top:3px; }
#panel.pack .recipe .rq .ok { color:#2f5a1e; }
#panel.pack .recipe .rq .miss { color:#8e1f14; }
#panel.pack .recipe .rd { font-size:11px; font-style:italic; color:#6a4c2a; margin-top:2px; }
#panel.pack .pfoot { margin-top:10px; font-size:11px; color:#6a4c2a; font-style:italic; text-align:center; }
`;
