import * as THREE from 'https://cdn.jsdelivr.net/npm/three@0.160.0/build/three.module.js';

const $=id=>document.getElementById(id);
const menu=$('menu'),hud=$('hud'),unsupported=$('unsupported');
let renderer,scene,camera,targets=[],mode='training',score=0,health=100,wave=1,ammo=30,reserve=90,weaponIndex=0,lastShot=0,preview=false,session=null,hitTestSource=null,viewerSpace=null,reticle=null,arenaPlaced=false,arenaPosition=null;
const weapons=[{name:'PULSE',damage:1,capacity:30,cooldown:450},{name:'RAPID',damage:1,capacity:45,cooldown:180},{name:'POWER',damage:2,capacity:10,cooldown:1000}];
function setStatus(s){$('status').textContent=s}
function initScene(){
 if(renderer)return;
 scene=new THREE.Scene();scene.background=null;
 camera=new THREE.PerspectiveCamera(70,innerWidth/innerHeight,.01,100);camera.position.set(0,1.6,4);
 renderer=new THREE.WebGLRenderer({antialias:true,alpha:true});renderer.setPixelRatio(Math.min(devicePixelRatio,2));renderer.setSize(innerWidth,innerHeight);renderer.xr.enabled=true;renderer.setClearColor(0x07111f,preview?1:0);
 document.body.appendChild(renderer.domElement);
 scene.add(new THREE.HemisphereLight(0x9deeff,0x182338,2));\n reticle=new THREE.Group();const ring=new THREE.Mesh(new THREE.RingGeometry(.10,.14,32),new THREE.MeshBasicMaterial({color:0x45f5ff,side:THREE.DoubleSide}));ring.rotation.x=-Math.PI/2;reticle.add(ring);reticle.matrixAutoUpdate=false;reticle.visible=false;scene.add(reticle);
 const light=new THREE.DirectionalLight(0xffffff,2);light.position.set(2,5,3);scene.add(light);
 const grid=new THREE.GridHelper(20,20,0x1a7890,0x173247);grid.position.y=0;scene.add(grid);
 renderer.setAnimationLoop(tick);
 addEventListener('resize',()=>{if(!camera)return;camera.aspect=innerWidth/innerHeight;camera.updateProjectionMatrix();renderer.setSize(innerWidth,innerHeight)});
}
function makeTarget(z=-3,x=(Math.random()-.5)*2.5,y=1+Math.random()*1.1){
 const group=new THREE.Group();group.position.set(x,y,z);
 const body=new THREE.Mesh(new THREE.IcosahedronGeometry(.22,1),new THREE.MeshStandardMaterial({color:0xff397d,emissive:0x8a123e,emissiveIntensity:1.3,metalness:.35,roughness:.25}));
 group.add(body);
 const ring=new THREE.Mesh(new THREE.TorusGeometry(.32,.025,8,40),new THREE.MeshBasicMaterial({color:0x36e5ff}));group.add(ring);
 group.userData={hp:2,body,ring};scene.add(group);targets.push(group);return group;
}
function resetGame(m){
 mode=m;arenaPlaced=preview;arenaPosition=null;$('placeArena').hidden=preview;score=0;health=100;wave=1;ammo=weapons[weaponIndex].capacity;reserve=90;targets.forEach(t=>scene.remove(t));targets=[];if(preview){for(let i=0;i<(mode==='solo'?4:5);i++)makeTarget(-2.5-Math.random()*2)}
 $('score').textContent=score;$('health').textContent=health;$('wave').textContent=wave;refreshAmmo();menu.hidden=true;unsupported.hidden=true;hud.hidden=false;
 $('message').textContent=mode==='solo'?'SURVIVE THE WAVES':'HIT THE TARGETS';setStatus(mode.toUpperCase());
}
function refreshAmmo(){$('ammo').textContent=ammo+' / '+reserve;$('weapon').textContent=weapons[weaponIndex].name}
function shoot(){
 if(!arenaPlaced){$('message').textContent='PLACE THE ARENA FIRST';return}
 const now=performance.now(),w=weapons[weaponIndex];if(now-lastShot<w.cooldown)return;lastShot=now;
 if(ammo<=0){$('message').textContent='RELOAD!';return}ammo--;refreshAmmo();
 const ray=new THREE.Raycaster();ray.setFromCamera(new THREE.Vector2(0,0),camera);
 const hits=ray.intersectObjects(targets.flatMap(t=>t.children),true);
 if(hits.length){const target=hits[0].object.parent;target.userData.hp-=w.damage;target.scale.multiplyScalar(.88);if(target.userData.hp<=0){scene.remove(target);targets=targets.filter(t=>t!==target);score+=10;$('score').textContent=score;$('message').textContent='TARGET DESTROYED +10';}else $('message').textContent='HIT!';}
 else $('message').textContent='MISS';
 if(mode==='solo'&&targets.length===0){wave++;$('wave').textContent=wave;for(let i=0;i<Math.min(4+wave,10);i++)makeTarget(-2.5-Math.random()*4);$('message').textContent='WAVE '+wave}
}
function reload(){const w=weapons[weaponIndex],n=Math.min(w.capacity-ammo,reserve);ammo+=n;reserve-=n;refreshAmmo();$('message').textContent=n?'RELOADED':'NO AMMO'}
function tick(time,frame){
 if(!renderer)return;
 if(frame&&hitTestSource&&viewerSpace&&!arenaPlaced){const hits=frame.getHitTestResults(hitTestSource);if(hits.length){const pose=hits[0].getPose(renderer.xr.getReferenceSpace());if(pose){reticle.visible=true;reticle.matrix.fromArray(pose.transform.matrix);}}else reticle.visible=false;}
 if(mode==='solo'&&!preview&&arenaPlaced){for(const t of targets){t.position.z+=.0007;if(t.position.z>camera.position.z-1.1){health-=5;t.position.z=-4-Math.random()*3;$('health').textContent=health;if(health<=0){mode='over';$('message').textContent='GAME OVER — SCORE '+score;setStatus('GAME OVER')}}}}
 renderer.render(scene,camera);
}
function placeArena(){if(preview){arenaPlaced=true;return}if(!reticle?.visible){if(hitTestSource){$('message').textContent='POINT AT A FLOOR OR TABLE';return}arenaPosition=new THREE.Vector3(0,0,-2.5)}else arenaPosition=new THREE.Vector3().setFromMatrixPosition(reticle.matrix);arenaPlaced=true;reticle.visible=false;$('placeArena').hidden=true;for(let i=0;i<(mode==='solo'?4:5);i++){const a=i*Math.PI*2/5,r=1.1+Math.random()*.5;makeTarget(arenaPosition.z-Math.cos(a)*r,arenaPosition.x+Math.sin(a)*r,arenaPosition.y+1.1+Math.random()*.5)}$('message').textContent='ARENA READY — AIM AND FIRE';}\nasync function startAR(m){
 initScene();preview=false;
 if(!navigator.xr||!(await navigator.xr.isSessionSupported('immersive-ar'))){menu.hidden=true;unsupported.hidden=false;setStatus('AR UNSUPPORTED');return}
 try{session=await navigator.xr.requestSession('immersive-ar',{requiredFeatures:['local'],optionalFeatures:['hit-test','dom-overlay'],domOverlay:{root:document.body}});await renderer.xr.setSession(session);resetGame(m);arenaPlaced=false;try{viewerSpace=await session.requestReferenceSpace('viewer');hitTestSource=await session.requestHitTestSource({space:viewerSpace});}catch(e){console.warn('Hit-test unavailable',e);$('message').textContent='SURFACE SCAN UNAVAILABLE';$('placeArena').textContent='START WITHOUT SURFACE SCAN';}session.addEventListener('end',()=>{session=null;hitTestSource=null;viewerSpace=null;reticle.visible=false;hud.hidden=true;menu.hidden=false;setStatus('READY')});}catch(e){console.warn(e);menu.hidden=true;unsupported.hidden=false;setStatus('CAMERA ERROR')}
}
function startPreview(m){preview=true;initScene();renderer.setClearColor(0x07111f,1);camera.position.set(0,1.6,4);resetGame(m);$('message').textContent='3D PREVIEW — AIM AND FIRE'}
$('startTraining').onclick=()=>startAR('training');$('startSolo').onclick=()=>startAR('solo');$('startPreview').onclick=()=>startPreview('training');$('fallbackPreview').onclick=()=>startPreview('training');
$('fire').addEventListener('pointerdown',e=>{e.preventDefault();shoot()});$('placeArena').onclick=placeArena;$('reload').onclick=reload;
$('weapon').onclick=()=>{weaponIndex=(weaponIndex+1)%weapons.length;ammo=weapons[weaponIndex].capacity;refreshAmmo()};
$('exit').onclick=async()=>{if(session)await session.end();else{hud.hidden=true;menu.hidden=false;setStatus('READY')}};
