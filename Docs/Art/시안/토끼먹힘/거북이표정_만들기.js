// 거북이의 충격받은 얼굴. 토끼의 공포 얼굴(토끼표정_만들기.py)과 같은 선 굵기·눈·식은땀·먹구름 줄을 거북이 얼굴의 눈·콧구멍·입 자리에 맞춘다
// node 거북이표정_만들기.js 나갈파일.html  → 크롬으로 1024x1024 캡처
const I='#17110D',BG='#86a565';
const eye=(x,dx)=>`<ellipse cx="${x}" cy="560" rx="128" ry="150" fill="#fff" stroke="${I}" stroke-width="13"/><circle cx="${x+dx}" cy="566" r="22" fill="#4A2F22"/><circle cx="${x+dx}" cy="566" r="14.5" fill="${I}"/><circle cx="${x+dx+8}" cy="558" r="6.5" fill="#fff"/>`;
const sweat=(x,y,s)=>`<path transform="translate(${x},${y}) scale(${s})" d="M0,-60 C-34,-6 -42,20 -32,42 C-18,64 18,64 32,42 C42,20 34,-6 0,-60Z" fill="#BFE6F7" stroke="#4E9CC4" stroke-width="8"/>`;
const gloom=[[432,330],[472,380],[512,350],[552,392],[592,336]].map(([x,y])=>`<path d="M${x},60 V${y}" stroke="#2F4466" stroke-width="9" stroke-opacity=".8"/>`).join('');
const brow=`<path d="M112,392 Q230,360 344,268 M680,268 Q794,360 912,392" fill="none" stroke="${I}" stroke-width="22"/>`;
const nose=`<path d="M480,712 l14,18 M544,712 l-14,18" stroke="${I}" stroke-width="13"/>`;
const mouth=`<path d="M404,862 Q424,808 456,832 Q484,854 512,828 Q540,854 568,832 Q600,808 620,862 Q638,934 590,928 Q550,902 512,926 Q474,902 434,928 Q386,934 404,862Z" fill="#5A1A22" stroke="${I}" stroke-width="12"/>`;
require('fs').writeFileSync(process.argv[2],`<body style="margin:0;background:${BG}"><svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024" stroke-linecap="round" stroke-linejoin="round">${gloom}${eye(252,16)}${eye(772,-16)}${brow}${nose}${mouth}${sweat(938,470,.95)}${sweat(82,520,.8)}</svg>`);
