const engine=new PharloomWorldEngine(document.getElementById('terrain'),
  document.getElementById('markers'),window.WORLD_MANIFEST);
engine.fitWorld(true);
(() => {
  const overlay=document.getElementById('progress');
  const ctx=overlay.getContext('2d');
  let rooms=[], last='';
  const e=engine;
  function paint(){

    const w=innerWidth,h=innerHeight;
    const visible=rooms.map(r=>[e.roomById.get(r.id),r.spots]).filter(([r])=>r);
    const state=[w,h,e.cam.x,e.cam.y,e.cam.halfH,e.layerId,...visible.flatMap(([r])=>[r.rx,r.ry])].join('/');
    if(state===last)return;
    last=state;
    overlay.width=w;overlay.height=h;
    const scale=h/(2*e.cam.halfH);
    for(const [r,spots] of visible){
      const x=w/2+(r.rx-e.cam.x)*scale,y=h/2-(r.ry-e.cam.y)*scale;
      ctx.strokeStyle='#ffe282';ctx.lineWidth=2;
      ctx.strokeRect(x,y-r.h*scale,r.w*scale,r.h*scale);
      for(const [lx,ly,kind] of spots){
        const px=x+lx*scale,py=y-ly*scale;
        ctx.beginPath();
        if(kind===2){
          ctx.moveTo(px,py-7);ctx.lineTo(px+6,py);ctx.lineTo(px,py+7);ctx.lineTo(px-6,py);ctx.closePath();
        }else ctx.arc(px,py,5,0,2*Math.PI);
        ctx.strokeStyle=kind===1?'#ffce55':'#fff2ca';
        if(kind!==1){ctx.fillStyle=kind===2?'#aa65ff':'#ed4046';ctx.fill()}
        ctx.stroke();
      }
    }
  }
  let running=false;
  function frame(now){
    e.renderFrame(now/1000);
    paint();
    requestAnimationFrame(frame);
  }
  window.ariadne={
    start(){
      if(!running){running=true;frame(performance.now())}
      return true;
    },
    layers(pins,models,names){e.showPinNames=names;e.enabledPins=new Set(pins);e.enabledEnts=new Set(models)},
    act(n){if(e.actMode!==n)e.setAct(n)},
    mark(a){rooms=a;last=''},
    zoom(f){e.camTarget.halfH=Math.min(2200,Math.max(6,e.camTarget.halfH/f))},
    area(name){
      e.exitToMain();
      const r=e.L.regions.find(r=>[r.cn,r.en,r.id].includes(name));
      if(r)e.focusRegion(r);else e.fitWorld();
    },
    room(id,layer){
      if(layer.startsWith('sub_'))e.enterSubscene(layer,id);
      else{
        e.exitToMain();
        if(layer.startsWith('inl_')&&!e.roomById.has(id))e.toggleInlineGroup(layer,true);
        e.focusRoom(id,true);
      }
      e.cam.halfH=e.camTarget.halfH=38;
    }
  };

})()
