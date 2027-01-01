// Editor-only equirectangular daylight bake. All values here are authored in display RGB.
Shader "Hidden/SOMANIA/UT06/CloudPainter" {
 SubShader {
  Pass {
   ZTest Always Cull Off ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 4.5
   #include "UnityCG.cginc"
   float3 _ToSun;
   float hash(float2 p){
    float3 q=frac(p.xyx*float3(.1031,.1073,.0973)); q+=dot(q,q.yzx+31.32);
    return frac((q.x+q.y)*q.z);
   }
   // Triangulated interpolation gives the puffs facets without the texture of realistic clouds.
   float noise(float2 p){
    float2 i=floor(p),f=frac(p);
    float a=hash(i),b=hash(i+float2(1,0)),c=hash(i+float2(0,1)),d=hash(i+1);
    return a+f.x*(b-a)+f.y*(c-a)+max(f.x+f.y-1,0)*(a+d-b-c)-.5;
   }
   float2 ell(float2 v,float2 r){
    float2 t=v/r;
    return float2((length(t)-1)*min(r.x,r.y),saturate(.53+.38*t.y-.14*t.x));
   }
   float blend(float a,float b,float k){float h=saturate(.5+.5*(b-a)/k);return lerp(b,a,h)-k*h*(1.0-h);}
   float bank(float2 p,float n){
    float d=ell(p-float2(0,.09),float2(1,.113)).x;
    d=blend(d,ell(p-float2(-.51,.14),float2(.27,.153)).x,.038);
    d=blend(d,ell(p-float2(-.30,.22),float2(.247,.222+n*.11)).x,.045);
    d=blend(d,ell(p-float2(.04,.26),float2(.34,.31+n*.18)).x,.068);
    d=blend(d,ell(p-float2(.32,.185),float2(.265,.232-n*.14)).x,.051);
    d=blend(d,ell(p-float2(.54,.12),float2(.225,.135)).x,.035);
    d=blend(d,ell(p-float2(.73,.075),float2(.152,.081)).x,.035);
    return d;
   }
   float3 cumulus(float3 sky,float2 ang,float4 place,float seed,float weight,float warm){
    float2 p=float2(frac((ang.x-place.x)/360+.5)*360-180,ang.y-place.y)/place.zw;
    if(abs(p.x)>1.16 || p.y<-.24 || p.y>1.24)return sky;
    float n=hash(float2(21,seed))-.5;
    p.x*=seed<0?-1:1;
    p.x+=p.y*n*.65;
    p.y*=1.0+.25*sin(seed*4.05+p.x*6.2)+.08*sin(seed+p.x*15);
    p.y-=.026*sin(3.6*p.x+seed);
    float2 t=float2(p.x*8,p.y*5)+seed*23.8;
    float folds=noise(t)*.087+noise(t*2.47)*.037+noise(t.yx*5.9)*.008;
    float d=bank(p,n)+folds;
    float lower=bank(p+float2(.11,.153),-n*.53)+folds*.68;
    float mid=bank(p+float2(-.225,.055),n*.78)+folds*.77;
    float3 cream=lerp(float3(1,.968,.956),float3(1,.920,.791),warm);
    float3 shade=lerp(float3(.605,.718,.933),float3(.902,.737,.855),warm);
    float lum=.40+.42*smoothstep(.02,.54,p.y)-.10*p.x;
    lum-=.18*(1-smoothstep(-.03,.01,lower));
    lum+=.14*(1-smoothstep(-.014,.009,mid));
    lum+=.23*smoothstep(-.052,.005,d)*smoothstep(.042,.18,p.y);
    lum+=.12*noise(t*.8);
    float3 rgb=lerp(shade,cream,saturate(lum));
    float alpha=(1-smoothstep(-.012,.008,d))*smoothstep(-.068,.06,p.y+folds*.6);
    return lerp(sky,rgb,weight*alpha);
   }
   float3 wisp(float3 sky,float2 a,float4 s,float amount){
    float2 p=float2(frac((a.x-s.x)/360+.5)*360-180,a.y-s.y)/s.zw;
    float l=abs(p.x);
    float d=abs(p.y+p.x*.35-p.x*p.x*.12+noise(p*float2(6,.6))*.37);
    float w=(1-smoothstep(.05,1.02,d/(max(.001,1-l*l))))*(1-smoothstep(.37,1,l));
    return lerp(sky,float3(1,.96,.93),w*amount);
   }
   float4 frag(v2f_img i):SV_Target {
    float2 az=float2((.5-i.uv.x)*360,(i.uv.y-.5)*180);
    float a=radians(az.x),h=radians(az.y);
    float3 ray=float3(cos(a)*cos(h),sin(h),sin(a)*cos(h));
    float sun=saturate(dot(ray,normalize(_ToSun)));
    float glow=pow(sun,4);
    float3 sky=lerp(float3(.795,.805,.970),float3(.473,.671,.979),smoothstep(-4,16,az.y));
    sky=lerp(sky,float3(.279,.469,.815),smoothstep(10,56,az.y));
    sky=lerp(sky,float3(.520,.559,.859),smoothstep(2,36,-az.y));
    sky+=float3(.204,.102,.029)*glow;
    sky+=float3(.066,.039,.017)*exp(-abs(az.y+1)*.22);
    float warm=saturate(.14+glow+smoothstep(12,-5,az.y)*.36);
    // Deliberate gaps on the Hall and gate axes, broad lower banks under the floating wing.
    sky=cumulus(sky,az,float4(91,-4,21,9),-18,.68,warm);
    sky=cumulus(sky,az,float4(35,-2,26,13),12,.68,warm);
    sky=cumulus(sky,az,float4(131,-1,27,12),-4,.71,warm);
    sky=cumulus(sky,az,float4(-10,-2,16,12),19,.67,warm);
    sky=cumulus(sky,az,float4(-65,-1,28,13),-21,.77,warm);
    sky=cumulus(sky,az,float4(-131,-3,36,16),27,.78,warm);
    sky=cumulus(sky,az,float4(176,0,17,11),29,.68,warm);
    sky=cumulus(sky,az,float4(43,5.2,24,19),5,.94,warm);
    sky=cumulus(sky,az,float4(106,3,26,15),-7,.93,warm);
    sky=cumulus(sky,az,float4(119,4.1,22,19),-1,.74,warm);
    sky=cumulus(sky,az,float4(8,8,19,12),-8,.86,warm);
    sky=cumulus(sky,az,float4(-39,2,27,20),-10,.88,warm);
    sky=cumulus(sky,az,float4(-96,4,26,13),15,.91,warm);
    sky=cumulus(sky,az,float4(-162,2,26,22),-6,.95,warm);
    sky=cumulus(sky,az,float4(158,6,16,10),23,.78,warm);
    sky=cumulus(sky,az,float4(65,-12,41,19),-41,.84,warm);
    sky=cumulus(sky,az,float4(122,-17,45,22),46,.90,warm);
    sky=cumulus(sky,az,float4(19,-22,45,31),-35,.88,warm);
    sky=cumulus(sky,az,float4(-48,-17,44,23),48,.85,warm);
    sky=cumulus(sky,az,float4(-118,-19,57,24),-50,.86,warm);
    sky=cumulus(sky,az,float4(179,-17,31,19),24,.78,warm);
    sky=cumulus(sky,az,float4(10,26,36,21),11,.63,warm);
    sky=cumulus(sky,az,float4(133,25,41,29),-12,.74,warm);
    sky=cumulus(sky,az,float4(-86,19,32,16),13,.65,warm);
    sky=wisp(sky,az,float4(74,6.7,11,.37),.56);
    sky=cumulus(sky,az,float4(82,8.0,8.5,4.0),24,.69,warm);
    sky=cumulus(sky,az,float4(60,-1.45,11,4.3),10,.71,warm);
    sky=cumulus(sky,az,float4(27,17,11,6.1),-5,.92,warm);
    sky=cumulus(sky,az,float4(-126,7,9,5.4),16,.84,warm);
    sky=wisp(sky,az,float4(41,16,23,.47),.47);
    sky=wisp(sky,az,float4(78,18,13,.32),.65);
    sky=wisp(sky,az,float4(-13,14,18,.46),.42);
    sky=wisp(sky,az,float4(-56,16,27,.64),.57);
    sky=wisp(sky,az,float4(-116,10,16,.48),.59);
    sky=wisp(sky,az,float4(177,16,24,.84),.49);
    sky=wisp(sky,az,float4(86,32,35,.98),.52);
    sky=lerp(sky,float3(1,.966,.868),saturate(.42*pow(sun,22)+.36*pow(sun,187)+smoothstep(.99961,.99972,sun)));
    return float4(saturate(sky),1);
   }
   ENDHLSL
  }
 }
}