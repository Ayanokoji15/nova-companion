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
 private lateinit var speechInput:EditText
 private val messages=mutableListOf<Pair<String,String>>()
 private lateinit var memory:CheckBox
 private lateinit var personality:Spinner
 private lateinit var language:Spinner
 private lateinit var intelligence:Spinner
 private val languageCodes=listOf("auto","pt-BR","en-US","zh-CN","es-ES","ja-JP","ko-KR","fr-FR","de-DE","ru-RU","it-IT")
 private fun languageCode()=languageCodes[language.selectedItemPosition.coerceIn(0,languageCodes.lastIndex)]
 private fun speechLocale()=if(languageCode()=="auto")Locale.getDefault() else Locale.forLanguageTag(languageCode())
 private fun saveMemory(){if(!memory.isChecked)return;runCatching{val arr=org.json.JSONArray();messages.takeLast(100).forEach{arr.put(org.json.JSONObject().put("role",it.first).put("content",it.second))};openFileOutput("history-v03.json",MODE_PRIVATE).bufferedWriter().use{it.write(arr.toString())}}}
 private fun restoreMemory(){runCatching{val arr=org.json.JSONArray(openFileInput("history-v03.json").bufferedReader().use{it.readText()});for(i in maxOf(0,arr.length()-100) until arr.length()){val obj=arr.getJSONObject(i);val role=obj.getString("role");if(role=="user"||role=="assistant"){val content=obj.getString("content");messages.add(role to content);add(if(role=="user")"Você" else "Nova",content)}};memory.isChecked=true}}
 private lateinit var chat:TextView
 private lateinit var scroll:ScrollView
 private fun dp(n:Int)=(n*resources.displayMetrics.density).toInt()
 override fun onCreate(savedInstanceState:Bundle?){
 super.onCreate(savedInstanceState)
 val root=LinearLayout(this).apply{orientation=LinearLayout.VERTICAL;setPadding(dp(20),dp(24),dp(20),dp(16));setBackgroundColor(Color.rgb(13,16,27))}
 root.addView(TextView(this).apply{text="NOVA COMPANION";textSize=25f;setTextColor(Color.WHITE)})
 root.addView(TextView(this).apply{text="Assistente híbrido • v0.5.1";setTextColor(0xffa9abc8.toInt());textSize=15f})
 val avatar=NovaAvatar(this);root.addView(avatar,LinearLayout.LayoutParams(-1,dp(132)))
 scroll=ScrollView(this)
 chat=TextView(this).apply{setTextColor(0xffe7e8f5.toInt());textSize=17f;setPadding(dp(14),dp(14),dp(14),dp(14))}
 scroll.addView(chat);root.addView(scroll,LinearLayout.LayoutParams(-1,0,1f))
 val voice=CheckBox(this).apply{text="Responder com voz";isChecked=true;setTextColor(Color.WHITE)}
 root.addView(voice)
 val settings=LinearLayout(this).apply{orientation=LinearLayout.VERTICAL;visibility=View.GONE}
 val settingsButton=Button(this).apply{text="Configurações"};root.addView(settingsButton);val settingsScroll=ScrollView(this).apply{visibility=View.GONE;addView(settings)};settings.visibility=View.VISIBLE;root.addView(settingsScroll,LinearLayout.LayoutParams(-1,dp(240)));settingsButton.setOnClickListener{val opening=settingsScroll.visibility!=View.VISIBLE;settingsScroll.visibility=if(opening)View.VISIBLE else View.GONE;scroll.visibility=if(opening)View.GONE else View.VISIBLE;avatar.visibility=if(opening)View.GONE else View.VISIBLE;settingsScroll.layoutParams=LinearLayout.LayoutParams(-1,0,1f);settingsButton.text=if(opening)"Voltar à conversa" else "Configurações"}
 settings.addView(TextView(this).apply{text="INTELIGÊNCIA E PRIVACIDADE";setTextColor(0xffb7a7ff.toInt());textSize=16f});val online=CheckBox(this).apply{text="Permitir IA online (envia mensagem ao Groq)";setTextColor(Color.WHITE)};settings.addView(online)
 val key=EditText(this).apply{hint="Chave Groq (não salva)";inputType=129;isSaveEnabled=false;setSingleLine(true);setTextColor(Color.WHITE);setHintTextColor(0xffa9abc8.toInt())};settings.addView(key)
 memory=CheckBox(this).apply{text="Salvar histórico local (sem criptografia)";setTextColor(Color.WHITE)};settings.addView(memory)
 settings.addView(TextView(this).apply{text="PERSONALIDADE E IDIOMA";setTextColor(0xffb7a7ff.toInt());textSize=16f});personality=Spinner(this);personality.adapter=ArrayAdapter(this,android.R.layout.simple_spinner_dropdown_item,listOf("Amigável","Profissional","Descontraída"));settings.addView(personality)
 language=Spinner(this);language.adapter=ArrayAdapter(this,android.R.layout.simple_spinner_dropdown_item,listOf("Automático","Português","English","中文","Español","日本語","한국어","Français","Deutsch","Русский","Italiano"));language.setSelection(1);settings.addView(language)
 intelligence=Spinner(this);intelligence.adapter=ArrayAdapter(this,android.R.layout.simple_spinner_dropdown_item,listOf("Rápido","Equilibrado","Avançado"));intelligence.setSelection(1);settings.addView(intelligence)
 settings.addView(TextView(this).apply{text="IA online recebe até 30 mensagens recentes. Voz depende dos idiomas instalados.";setTextColor(Color.WHITE)})
 val prefs=getSharedPreferences("nova_settings",MODE_PRIVATE);personality.setSelection(prefs.getInt("personality",0).coerceIn(0,2));language.setSelection(prefs.getInt("language",1).coerceIn(0,10));intelligence.setSelection(prefs.getInt("effort",1).coerceIn(0,2));voice.isChecked=prefs.getBoolean("voice",true);val save=Button(this).apply{text="Salvar preferências"};settings.addView(save);save.setOnClickListener{prefs.edit().putInt("personality",personality.selectedItemPosition).putInt("language",language.selectedItemPosition).putInt("effort",intelligence.selectedItemPosition).putBoolean("voice",voice.isChecked).apply();Toast.makeText(this,"Preferências salvas",Toast.LENGTH_SHORT).show()};val clear=Button(this).apply{text="Limpar memória"};settings.addView(clear);clear.setOnClickListener{android.app.AlertDialog.Builder(this).setMessage("Apagar conversa e histórico local?").setPositiveButton("Apagar"){_,_->messages.clear();chat.text="";deleteFile("history-v03.json")}.setNegativeButton("Cancelar",null).show()}
 val status=TextView(this).apply{text="Offline";setTextColor(0xffa9abc8.toInt())};root.addView(status)
 val input=EditText(this).apply{hint="Converse com a Nova";setTextColor(Color.WHITE);setHintTextColor(0xffa9abc8.toInt());setSingleLine(true);filters=arrayOf(android.text.InputFilter.LengthFilter(2000))}
 val button=Button(this).apply{text="Enviar";setBackgroundColor(0xff6657d9.toInt());setTextColor(Color.WHITE)}
 speechInput=input;val mic=Button(this).apply{text="Mic"};mic.setOnClickListener{try{val intent=android.content.Intent(android.speech.RecognizerIntent.ACTION_RECOGNIZE_SPEECH).putExtra(android.speech.RecognizerIntent.EXTRA_LANGUAGE_MODEL,android.speech.RecognizerIntent.LANGUAGE_MODEL_FREE_FORM).putExtra(android.speech.RecognizerIntent.EXTRA_LANGUAGE,speechLocale().toLanguageTag()).putExtra(android.speech.RecognizerIntent.EXTRA_PREFER_OFFLINE,true);tts?.stop();startActivityForResult(intent,40)}catch(e:Exception){status.text="Microfone indisponível. Use o ditado do teclado, se disponível."}};val row=LinearLayout(this);row.addView(input,LinearLayout.LayoutParams(0,-2,1f));row.addView(mic);row.addView(button);root.addView(row)
 setContentView(root)
 tts=TextToSpeech(this){status->if(status==TextToSpeech.SUCCESS){val engine=tts;val selected=engine?.voices?.firstOrNull{it.locale.language=="pt"&&!it.isNetworkConnectionRequired};if(selected!=null){engine?.voice=selected;ready=true}}}
 add("Nova","Olá! Sou a Nova. Digite ajuda para ver os comandos offline.")
 if(getFileStreamPath("history-v03.json").exists())android.app.AlertDialog.Builder(this).setMessage("Restaurar histórico local?").setPositiveButton("Restaurar"){_,_->restoreMemory()}.setNegativeButton("Não",null).show()
 button.setOnClickListener{val q=input.text.toString().trim();if(q.isNotEmpty()&&button.isEnabled){input.text.clear();add("Você",q);messages.add("user" to q);val reply=respond(q);fun finishAnswer(answer:String){if(isDestroyed||isFinishing)return;add("Nova",answer);messages.add("assistant" to answer);while(messages.size>100)messages.removeAt(0);saveMemory();if(voice.isChecked){val engine=tts;val loc=speechLocale();val selected=engine?.voices?.firstOrNull{it.locale.language==loc.language&&!it.isNetworkConnectionRequired};if(selected!=null){engine?.voice=selected;engine?.speak(answer.replace("**",""),TextToSpeech.QUEUE_FLUSH,null,"nova")}else add("Sistema","Voz offline indisponível para "+loc.toLanguageTag())};button.isEnabled=true;clear.isEnabled=true};if(reply.startsWith("Comando não reconhecido")&&online.isChecked&&key.text.isNotBlank()){val token=key.text.toString().trim();val context=messages.takeLast(30).toList();val style=personality.selectedItem.toString();val lang=languageCode();val effort=listOf("low","medium","high")[intelligence.selectedItemPosition.coerceIn(0,2)];button.isEnabled=false;clear.isEnabled=false;status.text="Consultando IA...";Thread{val result=runCatching{askOnline(context,token,style,lang,effort)};val answer=result.getOrNull();runOnUiThread{if(!isDestroyed&&!isFinishing){status.text=if(answer!=null)"Online" else if(result.exceptionOrNull()?.message=="Cota ou limite atingido")"Offline • limite da API atingido" else "Offline • IA indisponível";finishAnswer(answer?:"IA indisponível. Comandos locais continuam disponíveis; digite ajuda.")}}}.start()}else{status.text=if(online.isChecked&&key.text.isBlank())"Informe a chave Groq nas configurações" else "Offline • comando local";finishAnswer(reply)}}}
 }
 private fun add(who:String,msg:String){val styled=android.text.SpannableStringBuilder("$who: ");val pattern=Regex("""\*\*([^*\n]+)\*\*""");var last=0;for(m in pattern.findAll(msg)){styled.append(msg.substring(last,m.range.first));val start=styled.length;styled.append(m.groupValues[1]);styled.setSpan(android.text.style.StyleSpan(android.graphics.Typeface.BOLD),start,styled.length,android.text.Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);last=m.range.last+1};styled.append(msg.substring(last));styled.append("\n\n");chat.append(styled);scroll.post{scroll.fullScroll(View.FOCUS_DOWN)}}
 private fun respond(input:String):String{
 val q=input.lowercase(Locale.ROOT).trim().trimEnd('?','!','.')
 return when {
 q in listOf("oi","ola","olá","bom dia","boa tarde","boa noite")->"Olá! Que bom conversar com você. Como posso ajudar?"
 q in listOf("tudo bem","como vai")->"Estou pronta para ajudar! E você?"
 q=="ajuda"->"Comandos: hora, data, calc 2+3, informações do sistema."
 q=="informações do sistema"->"Android "+android.os.Build.VERSION.RELEASE+" • "+android.os.Build.MODEL
 q in listOf("hora","que horas são","que hora é","qual é a hora","horário")->"Agora são "+SimpleDateFormat("HH:mm",Locale.getDefault()).format(Date())
 q in listOf("data","que dia é hoje","que dia é esse","qual é a data","que dia é")->"Hoje é "+SimpleDateFormat("dd/MM/yyyy",Locale.getDefault()).format(Date())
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
 private fun askOnline(context:List<Pair<String,String>>,key:String,style:String,lang:String,effort:String):String{
 val connection=java.net.URL("https://api.groq.com/openai/v1/chat/completions").openConnection() as javax.net.ssl.HttpsURLConnection
 try{connection.requestMethod="POST";connection.connectTimeout=15000;connection.readTimeout=90000;connection.instanceFollowRedirects=false;connection.doOutput=true;connection.setRequestProperty("Authorization","Bearer "+key);connection.setRequestProperty("Content-Type","application/json")
 val messages=org.json.JSONArray().put(org.json.JSONObject().put("role","system").put("content","Você é Nova. Estilo: $style. Data e hora local: "+SimpleDateFormat("yyyy-MM-dd HH:mm:ss Z",Locale.ROOT).format(Date())+". Idioma: "+(if(lang=="auto")"responda no idioma da mensagem mais recente" else lang)+". Adapte a extensão, confira cálculos e código, admita incertezas. Não alegue executar ações no dispositivo ou acessar a internet."));context.forEach{messages.put(org.json.JSONObject().put("role",it.first).put("content",it.second))}
 val body=org.json.JSONObject().put("model","openai/gpt-oss-120b").put("messages",messages).put("max_completion_tokens",when(effort){"high"->8192;"low"->2048;else->4096}).put("reasoning_effort",effort).put("include_reasoning",false)
 connection.outputStream.use{it.write(body.toString().toByteArray(Charsets.UTF_8))}
 if(connection.responseCode==429)throw java.io.IOException("Cota ou limite atingido");if(connection.responseCode!=200)throw java.io.IOException("IA indisponível")
 val result=connection.inputStream.bufferedReader().use{it.readText()}
 val choice=org.json.JSONObject(result).getJSONArray("choices").getJSONObject(0);val answer=choice.getJSONObject("message").optString("content","");if(answer.isBlank())throw java.io.IOException("Resposta vazia");return if(choice.optString("finish_reason")=="length")answer+"\n[Resposta interrompida pelo limite de tokens.]" else answer
 }finally{connection.disconnect()}
 }
 override fun onActivityResult(requestCode:Int,resultCode:Int,data:android.content.Intent?){super.onActivityResult(requestCode,resultCode,data);if(requestCode==40&&resultCode==RESULT_OK){val value=data?.getStringArrayListExtra(android.speech.RecognizerIntent.EXTRA_RESULTS)?.firstOrNull();if(value!=null)speechInput.setText(value)}}
 override fun onDestroy(){tts?.stop();tts?.shutdown();super.onDestroy()}
}