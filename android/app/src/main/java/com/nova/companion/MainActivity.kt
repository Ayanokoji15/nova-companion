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
 root.addView(TextView(this).apply{text="Assistente híbrido • v0.2";setTextColor(0xffa9abc8.toInt());textSize=15f})
 scroll=ScrollView(this)
 chat=TextView(this).apply{setTextColor(0xffe7e8f5.toInt());textSize=17f;setPadding(dp(14),dp(14),dp(14),dp(14))}
 scroll.addView(chat);root.addView(scroll,LinearLayout.LayoutParams(-1,0,1f))
 val voice=CheckBox(this).apply{text="Responder com voz";isChecked=true;setTextColor(Color.WHITE)}
 root.addView(voice)
 val online=CheckBox(this).apply{text="Permitir IA online (envia mensagem ao Groq)";setTextColor(Color.WHITE)};root.addView(online)
 val key=EditText(this).apply{hint="Chave Groq (não salva)";inputType=129;setSingleLine(true);setTextColor(Color.WHITE);setHintTextColor(0xffa9abc8.toInt())};root.addView(key)
 val status=TextView(this).apply{text="Offline";setTextColor(0xffa9abc8.toInt())};root.addView(status)
 val input=EditText(this).apply{hint="Digite um comando";setTextColor(Color.WHITE);setHintTextColor(0xffa9abc8.toInt());setSingleLine(true);filters=arrayOf(android.text.InputFilter.LengthFilter(500))}
 val button=Button(this).apply{text="Enviar";setBackgroundColor(0xff6657d9.toInt());setTextColor(Color.WHITE)}
 val row=LinearLayout(this);row.addView(input,LinearLayout.LayoutParams(0,-2,1f));row.addView(button);root.addView(row)
 setContentView(root)
 tts=TextToSpeech(this){status->if(status==TextToSpeech.SUCCESS){val engine=tts;val selected=engine?.voices?.firstOrNull{it.locale.language=="pt"&&!it.isNetworkConnectionRequired};if(selected!=null){engine?.voice=selected;ready=true}}}
 add("Nova","Olá! Digite ajuda para ver os comandos offline.")
 button.setOnClickListener{val q=input.text.toString().trim();if(q.isNotEmpty()){input.text.clear();add("Você",q);val reply=respond(q);fun finishAnswer(answer:String){if(isDestroyed||isFinishing)return;add("Nova",answer);if(voice.isChecked){if(ready)tts?.speak(answer,TextToSpeech.QUEUE_FLUSH,null,"nova") else add("Sistema","Voz offline em português indisponível.")};button.isEnabled=true};if(reply.startsWith("Comando não reconhecido")&&online.isChecked&&key.text.isNotBlank()){val token=key.text.toString().trim();button.isEnabled=false;status.text="Consultando IA...";Thread{val answer=runCatching{askOnline(q,token)}.getOrNull();runOnUiThread{if(!isDestroyed&&!isFinishing){status.text=if(answer!=null)"Online" else "Offline • IA indisponível";finishAnswer(answer?:reply)}}}.start()}else{status.text="Offline • comando local";finishAnswer(reply)}}}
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
 private fun askOnline(text:String,key:String):String{
 val connection=java.net.URL("https://api.groq.com/openai/v1/chat/completions").openConnection() as javax.net.ssl.HttpsURLConnection
 try{connection.requestMethod="POST";connection.connectTimeout=15000;connection.readTimeout=25000;connection.instanceFollowRedirects=false;connection.doOutput=true;connection.setRequestProperty("Authorization","Bearer "+key);connection.setRequestProperty("Content-Type","application/json")
 val messages=org.json.JSONArray().put(org.json.JSONObject().put("role","system").put("content","Você é Nova, uma assistente amigável. Responda brevemente em português. Não alegue executar ações no dispositivo.")).put(org.json.JSONObject().put("role","user").put("content",text))
 val body=org.json.JSONObject().put("model","openai/gpt-oss-120b").put("messages",messages).put("max_completion_tokens",1024)
 connection.outputStream.use{it.write(body.toString().toByteArray(Charsets.UTF_8))}
 if(connection.responseCode!=200)throw java.io.IOException("IA indisponível")
 val result=connection.inputStream.bufferedReader().use{it.readText()}
 return org.json.JSONObject(result).getJSONArray("choices").getJSONObject(0).getJSONObject("message").getString("content")
 }finally{connection.disconnect()}
 }
 override fun onDestroy(){tts?.stop();tts?.shutdown();super.onDestroy()}
}