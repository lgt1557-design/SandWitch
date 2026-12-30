const X0=-22,X1=-6,ZF=-24.3,ZM=-14,ZB=-4,HX=-14,HZ=-18.3;
const SHELL=[0,7.31,14.62].map(d=>({m:'Floor',x:HX,z:HZ+d,clip:[d?-23.3:-99,ZB,-99,99],line:false})).concat([{m:'Posts',x:HX,z:HZ,clip:[-99,-20,-99,99]},{m:'ShopEntry',x:HX,z:HZ},
 {m:'Wall_Left',x:HX,z:HZ,clip:[-99,-9.3,-99,99]},{m:'Wall_Left',x:HX,z:HZ+5.3,clip:[-9.3,99,-99,99]},{m:'Wall_Right',x:HX,z:HZ,clip:[-99,-9.3,-99,99]},{m:'Wall_Right',x:HX,z:HZ+5.3,clip:[-9.3,99,-99,99]},{m:'Wall_Back',x:HX,z:HZ+5.3},
 {m:'Bar',x:-13.7,z:-16.31},{m:'BreadShelf',x:-21.37,z:-15,r:90},...[-19.9,-23.3].flatMap(z=>[-11.2,-14.2,-17.2].map(x=>({m:'GuestTable',x,z})))]);
ready.then(()=>{window.show=(c,i=[],p=[])=>{draw(c,SHELL.concat(i),p);$('#t').getContext('2d').drawImage(cv,0,0)};show([-14,16.23,-30.66],[{m:'MeatPrep',x:-14.4,z:-12},{m:'VegPrep',x:-11.8,z:-12},{m:'Bed',x:-6.8,z:-15.35},{m:'Pantry',x:-17.4,z:-13.6}],[{who:'witch',x:-13.7,z:-15.1},{x:-14.2,z:-19.9,i:1}]);window.OK=1});
