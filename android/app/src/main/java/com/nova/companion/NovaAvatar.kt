package com.nova.companion
import android.content.Context
import android.graphics.Canvas
import android.graphics.Paint
import android.graphics.Color
import android.graphics.Path
import android.view.View
class NovaAvatar(context:Context):View(context){
 private val p=Paint(Paint.ANTI_ALIAS_FLAG)
 private fun oval(c:Canvas,l:Float,t:Float,r:Float,b:Float,color:Int){p.color=color;c.drawOval(l,t,r,b,p)}
 override fun onDraw(c:Canvas){
 super.onDraw(c);val scale=minOf(width/180f,height/140f);c.save();c.translate(width/2f-90f*scale,0f);c.scale(scale,scale)
 oval(c,24f,3f,156f,135f,0xff30264d.toInt())
 oval(c,50f,7f,130f,119f,0xff7465c6.toInt())
 oval(c,62f,25f,118f,100f,0xffeac6c4.toInt())
 p.color=0xff9581e2.toInt();val hair=Path().apply{moveTo(53f,50f);quadTo(48f,9f,91f,9f);quadTo(131f,10f,129f,47f);quadTo(100f,52f,90f,30f);quadTo(70f,52f,53f,50f);close()};c.drawPath(hair,p)
 val blink=android.os.SystemClock.uptimeMillis()%4000>3800;val h=if(blink)2f else 9f
 oval(c,69f,58f,82f,58f+h,0xff34294d.toInt());oval(c,98f,58f,111f,58f+h,0xff34294d.toInt())
 p.color=0xffa45f79.toInt();p.strokeWidth=2f;p.style=Paint.Style.STROKE;c.drawArc(82f,77f,98f,89f,0f,180f,false,p);p.style=Paint.Style.FILL
 oval(c,55f,101f,125f,142f,0xff7465c6.toInt());c.restore();postInvalidateDelayed(100)
 }
}