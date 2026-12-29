"use strict";
const root=document.documentElement;
const reduced=matchMedia('(prefers-reduced-motion: reduce)').matches||matchMedia('(prefers-reduced-transparency: reduce)').matches;
const weak=reduced||navigator.hardwareConcurrency<=2||navigator.deviceMemory<=2||navigator.connection?.saveData;
let settings={};
try{settings=JSON.parse(localStorage.getItem('genoryn.display')||'{}')||{}}catch(e){}
root.dataset.fx=reduced?'low':settings.fx==='low'||settings.fx==='full'?settings.fx:weak?'low':'full';
root.dataset.theme=settings.theme==='light'?'light':'dark';

