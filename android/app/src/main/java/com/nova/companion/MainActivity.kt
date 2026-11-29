package com.nova.companion
import android.app.Activity
import android.os.Bundle
import android.graphics.Color
import android.speech.tts.TextToSpeech
import android.widget.*
import android.view.View
import java.util.Locale
import java.text.SimpleDateFormat
import java.util.Date
class MainActivity:Activity(){
 private var tts:TextToSpeech?=null
 private var ready=false
 private lateinit var chat:TextView
 private lateinit var scroll:ScrollView
 private fun dp(n:Int)=(n*resources.displayMetrics.density).toInt()
 override fun onCreate(savedInstanceState:Bundle?){
 super.onCreate(savedInstanceState)
 val root=LinearLayout(this).apply{orientation=LinearLayout.VERTICAL;setPadding(dp(20),dp(24),dp(20),dp(16));setBackgroundColor(Color.rgb(13,16,27))}
 root.addView(TextView(this).apply{text="N  •  NOVA COMPANION";textSize=25f;setTextColor(Color.WHITE)})
 root.addView(TextView(this).apply{text="Assistente local • v0.1";setTextColor(0xffa9abc8.toInt());textSize=15f})
 scroll=ScrollView(this)
 chat=TextView(this).apply{setTextColor(0xffe7e8f5.toInt());textSize=17f;setPadding(dp(14),dp(14),dp(14),dp(14))}
 scroll.addView(chat);root.addView(scroll,LinearLayout.LayoutParams(-1,0,1f))
 val voice=CheckBox(this).apply{text="Responder com voz";isChecked=true;setTextColor(Color.WHITE)}
 root.addView(voice)
 val input=EditText(this).apply{hint="Digite um comando";setTextColor(Color.WHITE);setHintTextColor(0xffa9abc8.toInt());setSingleLine(true);filters=arrayOf(android.text.InputFilter.LengthFilter(500))}
 val button=Button(this).apply{text="Enviar";setBackgroundColor(0xff6657d9.toInt());setTextColor(Color.WHITE)}
 val row=LinearLayout(this);row.addView(input,LinearLayout.LayoutParams(0,-2,1f));row.addView(button);root.addView(row)
 setContentView(root)
 tts=TextToSpeech(this){status->if(status==TextToSpeech.SUCCESS){val engine=tts;val selected=engine?.voices?.firstOrNull{it.locale.language=="pt"&&!it.isNetworkConnectionRequired};if(selected!=null){engine?.voice=selected;ready=true}}}
 add("Nova","Olá! Digite ajuda para ver os comandos offline.")
 button.setOnClickListener{val q=input.text.toString().trim();if(q.isNotEmpty()){input.text.clear();add("Você",q);val reply=respond(q);add("Nova",reply);if(voice.isChecked){if(ready)tts?.speak(reply,TextToSpeech.QUEUE_FLUSH,null,"nova") else add("Sistema","Voz offline em português indisponível.")}}}
 }
 private fun add(who:String,msg:String){chat.append("$who: $msg\n\n");scroll.post{scroll.fullScroll(View.FOCUS_DOWN)}}
 private fun respond(input:String):String{
 val q=input.lowercase(Locale.ROOT).trim()
 return when {
 q=="ajuda"->"Comandos: hora, data, calc 2+3."
 q=="hora"||q=="que horas são?"->"Agora são "+SimpleDateFormat("HH:mm",Locale.getDefault()).format(Date())
 q=="data"->"Hoje é "+SimpleDateFormat("dd/MM/yyyy",Locale.getDefault()).format(Date())
 q.startsWith("calc ")->calculate(q.substring(5))
 else->"Comando não reconhecido no modo offline. Digite ajuda."
 }}
 private fun calculate(s:String):String{
 val m=Regex("""^\s*(-?\d+(?:[.,]\d+)?)\s*([+\-*/])\s*(-?\d+(?:[.,]\d+)?)\s*$""").matchEntire(s)?:return "Use dois números e um operador, por exemplo calc 5*3."
 val a=m.groupValues[1].replace(',','.').toDoubleOrNull()?:return "Número inválido."
 val b=m.groupValues[3].replace(',','.').toDoubleOrNull()?:return "Número inválido."
 val op=m.groupValues[2];if(op=="/"&&b==0.0)return "Não é possível dividir por zero."
 val r=when(op){"+"->a+b;"-"->a-b;"*"->a*b;else->a/b}
 return if(r.isFinite())r.toString().removeSuffix(".0").replace('.',',') else "Resultado fora do limite."
 }
 override fun onDestroy(){tts?.stop();tts?.shutdown();super.onDestroy()}
}