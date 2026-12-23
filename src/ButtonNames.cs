/// <summary>What the Claude app calls its buttons, in each of its languages: English, French, German, Spanish, Italian, Portuguese, Indonesian, Hindi, Japanese, Korean.</summary>
/// <remarks>
/// Taken from the app's own translations. The languages never give one name to two of these roles, so all are looked for at once and the user has nothing to choose.
/// "Talk to Claude" and "End call" are in English only: the app gets their translations from its server. <see cref="CallButton"/> finds them by their place.
/// </remarks>
static class ButtonNames
{
    public static readonly string[]
        StartCall = { "Talk to Claude", "Use voice mode", "Utiliser le mode vocal", "Sprachmodus verwenden", "Usar el modo de voz", "Usar modo de voz", "Avvia la modalità vocale", "Gunakan mode suara", "वॉइस मोड शुरू करें", "音声モードを使用", "음성 모드 시작" },
        EndCall = { "End call", "End voice mode", "Quitter le mode vocal", "Sprachmodus beenden", "Finalizar modo de voz", "Termina modalità vocale", "Encerrar modo de voz", "Akhiri mode suara", "वॉइस मोड बंद करें", "音声モードを終了", "음성 모드 종료" },
        VoiceMode = { "Voice mode", "Mode vocal", "Sprachmodus", "Modo de voz", "Modalità vocale", "Mode suara", "वॉयस मोड", "音声モード", "음성 모드" },
        MuteMicrophone = { "Turn off microphone", "Désactiver le microphone", "Mikrofon ausschalten", "Desactivar micrófono", "Disattiva microfono", "Desativar microfone", "Nonaktifkan mikrofon", "माइक्रोफ़ोन बंद करें", "マイクをオフにする", "마이크 끄기" },
        UnmuteMicrophone = { "Turn on microphone", "Activer le microphone", "Mikrofon einschalten", "Activar micrófono", "Activar el micrófono", "Attiva microfono", "Ligar microfone", "Ativar microfone", "Nyalakan mikrofon", "Aktifkan mikrofon", "माइक्रोफ़ोन चालू करें", "マイクをオンにする", "마이크 켜기" },
        Stop = { "Stop", "Arrêter", "Stopp", "Detener", "Interrompi", "Parar", "Hentikan", "रोकें", "停止", "중지" },
        Dictate = { "Dictate", "Dicter", "Diktieren", "Dictar", "Detta", "Ditar", "Dikte", "बोलकर लिखें", "音声入力", "받아쓰기" },
        EndDictation = { "Finish dictating", "Stop dictation", "Terminer la dictée", "Arrêter la dictée", "Diktat beenden", "Diktat stoppen", "Terminar dictado", "Detener dictado", "Termina dettatura", "Interrompi dettatura", "Concluir ditado", "Parar ditado", "Selesai mendikte", "Hentikan dikte", "डिक्टेशन पूरा करें", "डिक्टेशन बंद करें", "音声入力を終了", "音声入力を停止", "받아쓰기 완료", "음성 입력 중지" },
        Send = { "Send message", "Send", "Envoyer le message", "Envoyer un message", "Envoyer", "Nachricht senden", "Senden", "Enviar mensaje", "Enviar", "Invia messaggio", "Invia", "Enviar mensagem", "Kirim pesan", "Kirim", "संदेश भेजें", "मैसेज भेजें", "भेजें", "メッセージを送信", "送信", "메시지 보내기", "보내기" };
}
