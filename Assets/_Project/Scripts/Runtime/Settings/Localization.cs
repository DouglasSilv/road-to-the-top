using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace RumoAoTopo
{
    /// <summary>
    /// Tradução da interface. O texto em português é a chave: <c>L.T("JOGAR!")</c> devolve a versão do idioma escolhido.
    /// Frases com números/nomes usam modelos com {0}, {1}... (ex.: "Vitória por {0} x {1}!"). Sem tradução = português.
    /// Os textos da UiKit passam por aqui automaticamente.
    /// </summary>
    public static class L
    {
        // { português, inglês, espanhol }
        static readonly string[][] Table =
        {
            // ---------- menu principal / opções ----------
            new[] { "DA VÁRZEA À SELEÇÃO", "FROM SUNDAY LEAGUE TO THE NATIONAL TEAM", "DEL POTRERO A LA SELECCIÓN" },
            new[] { "CONTINUAR", "CONTINUE", "CONTINUAR" },
            new[] { "Continuar", "Continue", "Continuar" },
            new[] { "NOVO JOGO", "NEW GAME", "NUEVO JUEGO" },
            new[] { "OPÇÕES", "OPTIONS", "OPCIONES" },
            new[] { "Bora continuar a subida, craque?", "Ready to keep climbing, champ?", "¿Seguimos subiendo, crack?" },
            new[] { "Eu sou o Marcão, seu empresário. Vamos montar essa carreira!", "I'm Marcão, your agent. Let's build this career!", "Soy Marcão, tu representante. ¡Armemos esta carrera!" },
            new[] { "Começar do zero? A carreira salva será apagada (o visual do jogador continua).", "Start from scratch? Your saved career will be erased (your player's look stays).", "¿Empezar de cero? Se borrará la carrera guardada (el aspecto del jugador se mantiene)." },
            new[] { "CANCELAR", "CANCEL", "CANCELAR" },
            new[] { "APAGAR E COMEÇAR", "ERASE AND START", "BORRAR Y EMPEZAR" },
            new[] { "IDIOMA", "LANGUAGE", "IDIOMA" },
            new[] { "GRÁFICOS", "GRAPHICS", "GRÁFICOS" },
            new[] { "BAIXO", "LOW", "BAJO" },
            new[] { "MÉDIO", "MEDIUM", "MEDIO" },
            new[] { "ALTO", "HIGH", "ALTO" },
            new[] { "SOM", "SOUND", "SONIDO" },
            new[] { "LIGADO", "ON", "ACTIVADO" },
            new[] { "DESLIGADO", "OFF", "DESACTIVADO" },
            new[] { "VIBRAÇÃO", "VIBRATION", "VIBRACIÓN" },
            new[] { "LIGADA", "ON", "ACTIVADA" },
            new[] { "DESLIGADA", "OFF", "DESACTIVADA" },
            new[] { "SEM ANÚNCIOS ✓", "NO ADS ✓", "SIN ANUNCIOS ✓" },
            new[] { "SEM ANÚNCIOS", "NO ADS", "SIN ANUNCIOS" },
            new[] { "MENU PRINCIPAL", "MAIN MENU", "MENÚ PRINCIPAL" },
            new[] { "FECHAR", "CLOSE", "CERRAR" },
            new[] { "Obrigado! Recompensas sem anúncios liberadas", "Thanks! Ad-free rewards unlocked", "¡Gracias! Recompensas sin anuncios activadas" },
            new[] { "CARREGANDO", "LOADING", "CARGANDO" },
            new[] { "CARREGANDO...", "LOADING...", "CARGANDO..." },
            new[] { "Aquecendo... já já é a boa!", "Warming up... almost there!", "Calentando... ¡ya casi!" },

            // ---------- navegação / início ----------
            new[] { "Início", "Home", "Inicio" },
            new[] { "Vestiário", "Locker", "Vestuario" },
            new[] { "Liga", "League", "Liga" },
            new[] { "Carreira", "Career", "Carrera" },
            new[] { "Treino", "Training", "Entreno" },
            new[] { "COMECE A CARREIRA", "START YOUR CAREER", "EMPIEZA TU CARRERA" },
            new[] { "NOVO TALENTO", "NEW TALENT", "NUEVO TALENTO" },
            new[] { "Sem clube  ·  16 anos", "No club  ·  16 years old", "Sin club  ·  16 años" },
            new[] { "FORMA", "FORM", "FORMA" },
            new[] { "Técnico", "Coach", "Técnico" },
            new[] { "Torcida", "Fans", "Afición" },
            new[] { "Imprensa", "Press", "Prensa" },
            new[] { "Olheiro", "Scout", "Ojeador" },
            new[] { "TÉCNICO", "COACH", "TÉCNICO" },
            new[] { "TORCIDA", "FANS", "AFICIÓN" },
            new[] { "IMPRENSA", "PRESS", "PRENSA" },
            new[] { "OLHEIRO", "SCOUT", "OJEADOR" },
            new[] { "Olha a boa! Bora começar a sua carreira lá na várzea?", "Here we go! Ready to start your career in the Sunday league?", "¡Vamos! ¿Empezamos tu carrera en el potrero?" },
            new[] { "Fim de temporada! Bora ver o balanço e as propostas.", "Season's over! Let's check the summary and the offers.", "¡Fin de temporada! Veamos el balance y las ofertas." },
            new[] { "Rodada de folga. Aproveita pra treinar!", "Rest round. Make the most of it and train!", "Jornada libre. ¡Aprovecha para entrenar!" },
            new[] { "Você é TITULAR contra o {0}! Bora pro jogo!", "You're STARTING against {0}! Let's go!", "¡Eres TITULAR contra {0}! ¡Vamos!" },
            new[] { "Hoje você entra no 2º tempo contra o {0}. Aproveita cada lance!", "You come on in the 2nd half against {0}. Make every play count!", "Hoy entras en el 2º tiempo contra {0}. ¡Aprovecha cada jugada!" },
            new[] { "Ficou fora dessa. Treina hoje que o técnico vê!", "You're out of this one. Train today, the coach is watching!", "Te quedaste fuera. ¡Entrena hoy que el técnico mira!" },
            new[] { "Você é titular. Mantenha a nota acima de 6,5 e o lugar é seu.", "You're a starter. Keep your rating above 6.5 and the spot is yours.", "Eres titular. Mantén la nota por encima de 6,5 y el puesto es tuyo." },
            new[] { "Você entra no segundo tempo. Treine todo dia e aproveite cada minuto em campo.", "You come on in the second half. Train every day and make every minute count.", "Entras en el segundo tiempo. Entrena cada día y aprovecha cada minuto." },
            new[] { "Hoje você fica fora. Treine e mostre que merece voltar.", "You're out today. Train and show you deserve to come back.", "Hoy te quedas fuera. Entrena y demuestra que mereces volver." },
            new[] { "A torcida ainda não te conhece. A primeira impressão é a que fica!", "The fans don't know you yet. First impressions last!", "La afición aún no te conoce. ¡La primera impresión es la que cuenta!" },
            new[] { "A arquibancada canta o seu nome! Você virou xodó da torcida.", "The stands are singing your name! You're the fans' favorite.", "¡La grada canta tu nombre! Eres el favorito de la afición." },
            new[] { "A torcida gostou do último jogo. Continue assim!", "The fans liked your last game. Keep it up!", "A la afición le gustó el último partido. ¡Sigue así!" },
            new[] { "A torcida espera mais de você no próximo jogo.", "The fans expect more from you next game.", "La afición espera más de ti en el próximo partido." },
            new[] { "Os jornais esperam o seu primeiro gol.", "The papers are waiting for your first goal.", "Los periódicos esperan tu primer gol." },
            new[] { "Você já marcou {0} gol(s) na temporada.", "You've scored {0} goal(s) this season.", "Ya marcaste {0} gol(es) en la temporada." },
            new[] { "Com mais jogos eu chego a uma estimativa mais precisa.", "With more games I'll get a more precise estimate.", "Con más partidos haré una estimación más precisa." },
            new[] { "Esta é a minha avaliação final.", "This is my final assessment.", "Esta es mi evaluación final." },
            new[] { "CHAMAR OLHEIRO  (ANÚNCIO)", "CALL THE SCOUT  (AD)", "LLAMAR AL OJEADOR  (ANUNCIO)" },
            new[] { "SUA HISTÓRIA COMEÇA AQUI", "YOUR STORY STARTS HERE", "TU HISTORIA EMPIEZA AQUÍ" },
            new[] { "COMEÇAR CARREIRA", "START CAREER", "EMPEZAR CARRERA" },
            new[] { "TEMPORADA ENCERRADA", "SEASON OVER", "TEMPORADA TERMINADA" },
            new[] { "RODADA DE FOLGA", "REST ROUND", "JORNADA LIBRE" },
            new[] { "VER BALANÇO", "SEE SUMMARY", "VER BALANCE" },
            new[] { "PRÓXIMO JOGO  ·  RODADA {0}", "NEXT MATCH  ·  ROUND {0}", "PRÓXIMO PARTIDO  ·  JORNADA {0}" },
            new[] { "JOGAR  ·  {0} LANCES", "PLAY  ·  {0} PLAYS", "JUGAR  ·  {0} JUGADAS" },
            new[] { "ENTRAR NO 2º TEMPO  ·  {0}", "COME ON IN THE 2ND HALF  ·  {0}", "ENTRAR EN EL 2º TIEMPO  ·  {0}" },
            new[] { "CONTRA O LÍDER", "AGAINST THE LEADER", "CONTRA EL LÍDER" },
            new[] { "DUELO DIRETO", "HEAD-TO-HEAD", "DUELO DIRECTO" },
            new[] { "FORA DE CASA", "AWAY", "DE VISITANTE" },
            new[] { "Rodada de folga.", "Rest round.", "Jornada libre." },
            new[] { "Você ficou fora contra {0}. Treine para voltar a ser relacionado.", "You were left out against {0}. Train to get back in the squad.", "Quedaste fuera contra {0}. Entrena para volver a ser convocado." },
            new[] { "Bem-vindo ao {0}!", "Welcome to {0}!", "¡Bienvenido a {0}!" },
            new[] { "Contrato assinado com o {0}!", "Contract signed with {0}!", "¡Contrato firmado con {0}!" },
            new[] { "Você já está no seu limite nesse atributo", "You're already at your limit in this attribute", "Ya estás en tu límite en este atributo" },

            // ---------- pré-jogo / hub ----------
            new[] { "Rodada {0} de {1}", "Round {0} of {1}", "Jornada {0} de {1}" },
            new[] { "EM CASA", "HOME", "LOCAL" },
            new[] { "FORA", "AWAY", "VISITANTE" },
            new[] { "SEU PAPEL", "YOUR ROLE", "TU PAPEL" },
            new[] { "LANCES", "PLAYS", "JUGADAS" },
            new[] { "CONFIANÇA", "TRUST", "CONFIANZA" },
            new[] { "TABELA", "TABLE", "TABLA" },
            new[] { "UNIFORMES", "KITS", "UNIFORMES" },
            new[] { "JOGADOR", "PLAYER", "JUGADOR" },
            new[] { "ENCERRAR TEMPORADA", "END SEASON", "TERMINAR TEMPORADA" },
            new[] { "AVANÇAR RODADA", "NEXT ROUND", "AVANZAR JORNADA" },
            new[] { "SIMULAR RODADA", "SIMULATE ROUND", "SIMULAR JORNADA" },
            new[] { "JOGAR!", "PLAY!", "¡JUGAR!" },
            new[] { "ENTRAR NO 2º TEMPO", "COME ON IN THE 2ND HALF", "ENTRAR EN EL 2º TIEMPO" },
            new[] { "As cores estão parecidas: troque um dos uniformes.", "The colors are too similar: change one of the kits.", "Los colores se parecen: cambia uno de los uniformes." },
            new[] { "PRONTO", "DONE", "LISTO" },
            new[] { "TITULAR", "STARTER", "TITULAR" },
            new[] { "RESERVA", "SUB", "SUPLENTE" },
            new[] { "MORAL", "MORALE", "MORAL" },
            new[] { "CONFIANÇA DO TÉCNICO", "COACH'S TRUST", "CONFIANZA DEL TÉCNICO" },
            new[] { "VALOR DE MERCADO", "MARKET VALUE", "VALOR DE MERCADO" },
            new[] { "POTENCIAL", "POTENTIAL", "POTENCIAL" },
            new[] { "segundo o olheiro", "according to the scout", "según el ojeador" },
            new[] { "olheiro avaliando", "scout evaluating", "ojeador evaluando" },
            new[] { "JOGOS", "GAMES", "PARTIDOS" },
            new[] { "GOLS", "GOALS", "GOLES" },
            new[] { "ASSIST.", "ASSISTS", "ASIST." },
            new[] { "números grandes = temporada  ·  pequenos = carreira", "big numbers = season  ·  small = career", "números grandes = temporada  ·  pequeños = carrera" },
            new[] { "VER MINHA CARREIRA", "SEE MY CAREER", "VER MI CARRERA" },
            new[] { "CLUBE", "CLUB", "CLUB" },
            new[] { "Última temporada: ", "Last season: ", "Última temporada: " },
            new[] { "TEMPORADA {0}", "SEASON {0}", "TEMPORADA {0}" },
            new[] { "CAMPEÃO!", "CHAMPIONS!", "¡CAMPEÓN!" },
            new[] { "{0}º LUGAR", "{0}TH PLACE", "{0}º PUESTO" },
            new[] { "   ·  ACESSO!", "   ·  PROMOTED!", "   ·  ¡ASCENSO!" },
            new[] { "   ·  REBAIXADO", "   ·  RELEGATED", "   ·  DESCENDIDO" },
            new[] { "Jogos", "Games", "Partidos" },
            new[] { "Gols", "Goals", "Goles" },
            new[] { "Assist.", "Assists", "Asist." },
            new[] { "Passes", "Passes", "Pases" },
            new[] { "Chutes", "Shots", "Tiros" },
            new[] { "Agora você tem {0} anos  ·  geral {1}", "You're now {0}  ·  overall {1}", "Ahora tienes {0} años  ·  media {1}" },
            new[] { "Nenhuma proposta desta vez.", "No offers this time.", "Ninguna oferta esta vez." },
            new[] { "Jogue mais e com nota acima de 6,6 para chamar a atenção dos clubes maiores.", "Play more with ratings above 6.6 to catch the eye of bigger clubs.", "Juega más y con nota superior a 6,6 para llamar la atención de clubes más grandes." },
            new[] { "PRÓXIMA TEMPORADA", "NEXT SEASON", "PRÓXIMA TEMPORADA" },
            new[] { "PROPOSTAS RECEBIDAS", "OFFERS RECEIVED", "OFERTAS RECIBIDAS" },
            new[] { "ACEITAR", "ACCEPT", "ACEPTAR" },
            new[] { "FICAR NO CLUBE", "STAY AT THE CLUB", "QUEDARSE EN EL CLUB" },

            // ---------- criação / peneira ----------
            new[] { "ONDE VOCÊ COMEÇA?", "WHERE DO YOU START?", "¿DÓNDE EMPIEZAS?" },
            new[] { "QUEM É VOCÊ?", "WHO ARE YOU?", "¿QUIÉN ERES?" },
            new[] { "Seu nome", "Your name", "Tu nombre" },
            new[] { "Sua nacionalidade", "Your nationality", "Tu nacionalidad" },
            new[] { "Buscar país...", "Search country...", "Buscar país..." },
            new[] { "Nenhum país encontrado.", "No country found.", "Ningún país encontrado." },
            new[] { "Em qual país você quer começar? Você joga uma peneira lá e só clubes da divisão mais baixa vão te procurar.", "Which country do you want to start in? You'll play a trial there and only lowest-division clubs will come for you.", "¿En qué país quieres empezar? Jugarás una prueba allí y solo clubes de la división más baja te buscarán." },
            new[] { "VOLTAR", "BACK", "VOLVER" },
            new[] { "PRÓXIMO", "NEXT", "SIGUIENTE" },
            new[] { "IR PARA A PENEIRA", "GO TO THE TRIAL", "IR A LA PRUEBA" },
            new[] { "Atenção: começar de novo apaga a carreira atual.", "Warning: starting over erases your current career.", "Atención: empezar de nuevo borra la carrera actual." },
            new[] { "A PENEIRA", "THE TRIAL", "LA PRUEBA" },
            new[] { "DOMINGO, 8 DA MANHÃ", "SUNDAY, 8 AM", "DOMINGO, 8 DE LA MAÑANA" },
            new[] { "Quanto melhor a sua nota, mais propostas você recebe.", "The better your rating, the more offers you get.", "Cuanto mejor sea tu nota, más ofertas recibirás." },
            new[] { "4 LANCES", "4 PLAYS", "4 JUGADAS" },
            new[] { "TEM FALTA COM BARREIRA", "INCLUDES A FREE KICK", "INCLUYE UN TIRO LIBRE" },
            new[] { "Joga simples e chuta com vontade!", "Keep it simple and shoot with conviction!", "¡Juega simple y patea con ganas!" },
            new[] { "ENTRAR EM CAMPO", "TAKE THE FIELD", "SALIR AL CAMPO" },
            new[] { "PROPOSTAS", "OFFERS", "OFERTAS" },
            new[] { "NOTA", "RATING", "NOTA" },
            new[] { "1 clube da {0} quer você:", "1 club from {0} wants you:", "1 club de la {0} te quiere:" },
            new[] { "{0} clubes da {1} querem você:", "{0} clubs from {1} want you:", "{0} clubes de la {1} te quieren:" },
            new[] { "MELHOR PROPOSTA", "BEST OFFER", "MEJOR OFERTA" },
            new[] { "ASSINAR", "SIGN", "FIRMAR" },
            new[] { "Olha a boa! {0} clubes querem você. Escolhe com carinho!", "Look at that! {0} clubs want you. Choose wisely!", "¡Mira eso! {0} clubes te quieren. ¡Elige con cariño!" },
            new[] { "Uma proposta já é uma boa! Na próxima peneira, nota acima de 6,5 rende mais.", "One offer is a good start! Next trial, a rating above 6.5 gets you more.", "¡Una oferta ya es algo! En la próxima prueba, nota superior a 6,5 da más." },

            // ---------- vestiário / treino ----------
            new[] { "VESTIÁRIO", "LOCKER ROOM", "VESTUARIO" },
            new[] { "ROSTO", "FACE", "CARA" },
            new[] { "CABELO", "HAIR", "PELO" },
            new[] { "CHUTEIRA", "BOOTS", "BOTAS" },
            new[] { "ESTILO", "STYLE", "ESTILO" },
            new[] { "Pele", "Skin", "Piel" },
            new[] { "Olhos", "Eyes", "Ojos" },
            new[] { "Sobrancelha", "Eyebrows", "Cejas" },
            new[] { "Boca e barba", "Mouth and beard", "Boca y barba" },
            new[] { "Barba: sim", "Beard: yes", "Barba: sí" },
            new[] { "Barba: não", "Beard: no", "Barba: no" },
            new[] { "Corte", "Cut", "Corte" },
            new[] { "Cor da chuteira", "Boot color", "Color de botas" },
            new[] { "Comemoração de gol", "Goal celebration", "Celebración de gol" },
            new[] { "EM BREVE NA LOJA", "SOON IN THE STORE", "PRONTO EN LA TIENDA" },
            new[] { "TESTAR", "TRY", "PROBAR" },
            new[] { "Cobrança de pênalti", "Penalty style", "Cobro de penal" },
            new[] { "Cobrança de falta", "Free kick style", "Cobro de tiro libre" },
            new[] { "O jeito de bater é só visual: não muda a chance de gol.", "The kicking style is just visual: it doesn't change the chance to score.", "La forma de patear es solo visual: no cambia la probabilidad de gol." },
            new[] { "TREINO DO DIA", "TODAY'S TRAINING", "ENTRENO DEL DÍA" },
            new[] { "Comece a carreira para treinar.", "Start your career to train.", "Empieza tu carrera para entrenar." },
            new[] { "SESSÕES", "SESSIONS", "SESIONES" },
            new[] { "Treino é a boa: cada sessão vale +1!", "Training pays off: each session is worth +1!", "Entrenar vale la pena: ¡cada sesión suma +1!" },
            new[] { "Descansa um pouco, craque. Já já tem mais treino!", "Rest a bit, champ. More training soon!", "Descansa un poco, crack. ¡Pronto hay más entreno!" },
            new[] { "Sessão disponível!", "Session available!", "¡Sesión disponible!" },
            new[] { "Potencial: ? (o olheiro ainda está avaliando)", "Potential: ? (the scout is still evaluating)", "Potencial: ? (el ojeador aún está evaluando)" },
            new[] { "Atual: {0}", "Current: {0}", "Actual: {0}" },
            new[] { "+1  TREINAR", "+1  TRAIN", "+1  ENTRENAR" },
            new[] { "Finalização", "Finishing", "Definición" },
            new[] { "Passe", "Passing", "Pase" },
            new[] { "Força do chute", "Shot power", "Potencia de tiro" },
            new[] { "Frieza", "Composure", "Sangre fría" },
            new[] { "Drible", "Dribbling", "Regate" },
            new[] { "DRI", "DRI", "REG" },
            new[] { "PERDEU A BOLA", "LOST THE BALL", "PERDIÓ EL BALÓN" },

            // ---------- partida ----------
            new[] { "VOCÊ", "YOU", "TÚ" },
            new[] { "Toque na tela para agir antes", "Tap the screen to act early", "Toca la pantalla para actuar antes" },
            new[] { "Cruzamento! Deslize para finalizar", "Cross! Swipe to finish", "¡Centro! Desliza para rematar" },
            new[] { "Bola chegando! Deslize para finalizar", "Ball incoming! Swipe to finish", "¡Llega el balón! Desliza para rematar" },
            new[] { "Deslize para o gol: quanto mais longe, mais forte", "Swipe toward goal: the longer, the harder", "Desliza hacia el arco: cuanto más largo, más fuerte" },
            new[] { "Deslize: para o gol = chute, para um companheiro = passe", "Swipe: toward goal = shot, toward a teammate = pass", "Desliza: hacia el arco = tiro, hacia un compañero = pase" },
            new[] { "TOQUE NA BOLA!  ·  onde você toca = onde o pé bate", "TAP THE BALL!  ·  where you tap = where you strike it", "¡TOCA EL BALÓN!  ·  donde tocas = donde pegas" },
            new[] { "VOLTAR LANCE · GRÁTIS", "UNDO PLAY · FREE", "DESHACER JUGADA · GRATIS" },
            new[] { "VOLTAR LANCE · ANÚNCIO ({0})", "UNDO PLAY · AD ({0})", "DESHACER JUGADA · ANUNCIO ({0})" },
            new[] { "SEM VOLTAS", "NO UNDOS LEFT", "SIN DESHACER" },
            new[] { "SEM ALVO", "NO TARGET", "SIN OBJETIVO" },
            new[] { "CHUTE · ", "SHOT · ", "TIRO · " },
            new[] { "PASSE · ", "PASS · ", "PASE · " },
            new[] { "NA MEDIDA", "JUST RIGHT", "JUSTO" },
            new[] { "FRACO", "WEAK", "DÉBIL" },
            new[] { "FORTE DEMAIS", "TOO HARD", "DEMASIADO FUERTE" },
            new[] { "toque para continuar", "tap to continue", "toca para continuar" },
            new[] { "toque para pular", "tap to skip", "toca para saltar" },
            new[] { "toque para pular »", "tap to skip »", "toca para saltar »" },
            new[] { "toque para continuar »", "tap to continue »", "toca para continuar »" },
            new[] { "PULAR", "SKIP", "SALTAR" },
            new[] { "Batida: {0}", "Strike: {0}", "Golpeo: {0}" },
            new[] { "PERFEITO!", "PERFECT!", "¡PERFECTO!" },
            new[] { "perfeito!", "perfect!", "¡perfecto!" },
            new[] { "BOA!", "GOOD!", "¡BIEN!" },
            new[] { "boa!", "good!", "¡bien!" },
            new[] { "ATRASADO", "LATE", "TARDE" },
            new[] { "atrasado", "late", "tarde" },
            new[] { "ADIANTADO", "EARLY", "TEMPRANO" },
            new[] { "adiantado", "early", "temprano" },
            new[] { "FUROU!", "WHIFFED!", "¡LA PIFIÓ!" },
            new[] { "GOL SEU!", "YOUR GOAL!", "¡GOL TUYO!" },
            new[] { "GOL! ASSISTÊNCIA SUA!", "GOAL! YOUR ASSIST!", "¡GOL! ¡ASISTENCIA TUYA!" },
            new[] { "GOL DO TIME!", "TEAM GOAL!", "¡GOL DEL EQUIPO!" },
            new[] { "DESARMADO", "TACKLED", "TE LA QUITARON" },
            new[] { "Desarmado!", "Tackled!", "¡Te la quitaron!" },
            new[] { "Mire no gol!", "Aim at the goal!", "¡Apunta al arco!" },
            new[] { "Mire no gol ou num companheiro", "Aim at the goal or a teammate", "Apunta al arco o a un compañero" },
            new[] { "GOOOL!", "GOOOAL!", "¡GOOOL!" },
            new[] { "Encaixou!", "Caught it!", "¡Atajó!" },
            new[] { "Defendeu!", "Saved!", "¡Atajada!" },
            new[] { "Na trave!", "Off the post!", "¡Al palo!" },
            new[] { "Pra fora!", "Wide!", "¡Afuera!" },
            new[] { "Bloqueado!", "Blocked!", "¡Bloqueado!" },
            new[] { "Interceptado!", "Intercepted!", "¡Interceptado!" },
            new[] { "Passe errado", "Bad pass", "Pase errado" },
            new[] { "Passe certo!", "Good pass!", "¡Buen pase!" },
            new[] { "O GOLEIRO ENCAIXOU", "THE KEEPER HOLDS IT", "EL ARQUERO LA ATRAPA" },
            new[] { "DEFESA DO GOLEIRO", "KEEPER SAVE", "ATAJADA DEL ARQUERO" },
            new[] { "PRA FORA!", "WIDE!", "¡AFUERA!" },
            new[] { "NA TRAVE!", "OFF THE POST!", "¡AL PALO!" },
            new[] { "CHUTE BLOQUEADO", "SHOT BLOCKED", "TIRO BLOQUEADO" },
            new[] { "PASSE INTERCEPTADO", "PASS INTERCEPTED", "PASE INTERCEPTADO" },
            new[] { "PASSE SEM DESTINO", "PASS TO NOBODY", "PASE SIN DESTINO" },
            new[] { "LANCE PERDIDO", "PLAY LOST", "JUGADA PERDIDA" },
            new[] { "Lance voltou!", "Play rewound!", "¡Jugada deshecha!" },
            new[] { "{0}'  ·  GOL DELES {1}x{2}", "{0}'  ·  THEY SCORED {1}-{2}", "{0}'  ·  GOL DE ELLOS {1}x{2}" },
            new[] { "{0}'  ·  GOL NOSSO {1}x{2}", "{0}'  ·  WE SCORED {1}-{2}", "{0}'  ·  GOL NUESTRO {1}x{2}" },
            new[] { "FIM DE JOGO", "FULL TIME", "FINAL DEL PARTIDO" },
            new[] { "SUA NOTA", "YOUR RATING", "TU NOTA" },
            new[] { "IMPACTO NA CARREIRA", "CAREER IMPACT", "IMPACTO EN LA CARRERA" },
            new[] { "PARTIDA AMISTOSA", "FRIENDLY MATCH", "PARTIDO AMISTOSO" },
            new[] { "Partida rápida não altera a sua carreira.", "Quick matches don't affect your career.", "El partido rápido no afecta tu carrera." },
            new[] { "VOLTAR AO MENU", "BACK TO MENU", "VOLVER AL MENÚ" },
            new[] { "CHUTE SECO", "DRIVEN SHOT", "TIRO SECO" },
            new[] { "CAVADINHA", "CHIP", "VASELINA" },
            new[] { "FOLHA SECA", "DIPPING SHOT", "HOJA SECA" },
            new[] { "CURVA À DIREITA", "CURL RIGHT", "COMBA A LA DERECHA" },
            new[] { "CURVA À ESQUERDA", "CURL LEFT", "COMBA A LA IZQUIERDA" },

            new[] { "PEDALADA!", "STEP-OVER!", "¡BICICLETA!" },
            new[] { "ELÁSTICO!", "ELASTICO!", "¡ELÁSTICA!" },
            new[] { "CANETA!", "NUTMEG!", "¡CAÑO!" },
            new[] { "CHAPÉU!", "OVER HIS HEAD!", "¡SOMBRERO!" },
            new[] { "ROLETA!", "ROULETTE!", "¡RULETA!" },
            new[] { "CORTE SECO!", "SHARP CUT!", "¡RECORTE!" },
            new[] { "ARRANCADA!", "KNOCK AND RUN!", "¡ARRANQUE!" },

            // ---------- cenas ----------
            new[] { "Respira fundo. A torcida já está cantando lá fora.", "Deep breath. The fans are already singing out there.", "Respira hondo. La afición ya canta allá afuera." },
            new[] { "Peneira no Amigos da Várzea. Olheiros na arquibancada.", "Trial at Amigos da Várzea. Scouts in the stands.", "Prueba en el Amigos da Várzea. Ojeadores en la grada." },
            new[] { "Os times entram em campo. A torcida explode!", "The teams walk out. The crowd erupts!", "Los equipos salen al campo. ¡La afición estalla!" },
            new[] { "Perfilados. Hora do hino.", "Lined up. Anthem time.", "Formados. Hora del himno." },
            new[] { "Agora é com você.", "Now it's up to you.", "Ahora depende de ti." },
            new[] { "Fim de jogo: {0} x {1}. O árbitro guarda a bola para o dono da noite...", "Full time: {0}-{1}. The referee saves the ball for the man of the night...", "Final: {0} x {1}. El árbitro guarda el balón para el dueño de la noche..." },
            new[] { "HAT-TRICK! {0} gols e a bola do jogo é de {1}.", "HAT-TRICK! {0} goals and the match ball goes to {1}.", "¡HAT-TRICK! {0} goles y el balón del partido es de {1}." },
            new[] { "Atuação de gala! Nota {0} e a torcida grita o nome de {1}.", "A masterclass! Rated {0} and the crowd chants {1}'s name.", "¡Actuación de gala! Nota {0} y la afición grita el nombre de {1}." },
            new[] { "Vitória por {0} x {1}! Três pontos na conta.", "Win by {0}-{1}! Three points in the bag.", "¡Victoria por {0} x {1}! Tres puntos a la cuenta." },
            new[] { "Empate em {0} x {1}. Cumprimento ao adversário e foco no próximo jogo.", "{0}-{1} draw. Shake hands and focus on the next game.", "Empate {0} x {1}. Saludo al rival y foco en el próximo partido." },
            new[] { "Derrota por {0} x {1}. Dói...", "Lost {0}-{1}. That hurts...", "Derrota por {0} x {1}. Duele..." },
            new[] { "Cabeça erguida. O próximo jogo vem aí.", "Head up. The next game is coming.", "Cabeza en alto. Viene el próximo partido." },
            new[] { "{0} x {1}. Uma noite para esquecer... ou para lembrar e dar a volta por cima.", "{0}-{1}. A night to forget... or to remember and bounce back.", "{0} x {1}. Una noche para olvidar... o para recordar y levantarse." },
            new[] { "O time venceu, mas {0} sabe que pode jogar muito mais.", "The team won, but {0} knows there's a lot more to give.", "El equipo ganó, pero {0} sabe que puede jugar mucho más." },
            new[] { "Fim da peneira. Os olheiros anotaram tudo: nota {0}.", "Trial over. The scouts wrote it all down: rating {0}.", "Fin de la prueba. Los ojeadores anotaron todo: nota {0}." },
            new[] { "Seis da manhã. O bairro ainda dorme... e você já está no campinho.", "Six in the morning. The neighborhood is still asleep... and you're already on the pitch.", "Seis de la mañana. El barrio aún duerme... y tú ya estás en la canchita." },
            new[] { "Mil chutes por semana. Todo santo dia, faça chuva ou faça sol.", "A thousand shots a week. Every single day, rain or shine.", "Mil tiros por semana. Todos los días, llueva o haga sol." },
            new[] { "Ô, moleque! Chega aqui um minutinho.", "Hey, kid! Come here a minute.", "¡Eh, chaval! Ven un minuto." },
            new[] { "Domingo tem peneira no campo do Amigos da Várzea. Vai ter olheiro de clube profissional na arquibancada.", "There's a trial on Sunday at Amigos da Várzea. Pro club scouts will be in the stands.", "El domingo hay prueba en la cancha del Amigos da Várzea. Habrá ojeadores de clubes profesionales." },
            new[] { "Eu vou estar lá, Seu Zé. Pode apostar.", "I'll be there, Mr. Zé. You can count on it.", "Allí estaré, don Zé. Puede apostar." },
            new[] { "Joga simples e chuta com vontade. E lembra: bate embaixo da bola que ela sobe por cima da barreira.", "Keep it simple and shoot with conviction. And remember: hit under the ball and it goes over the wall.", "Juega simple y patea con ganas. Y recuerda: pégale abajo al balón y pasa por encima de la barrera." },
            new[] { "Uma sala pequena, quatro jornalistas e muita expectativa: o {0} apresenta seu novo reforço.", "A small room, four journalists and lots of expectation: {0} presents its new signing.", "Una sala pequeña, cuatro periodistas y mucha expectativa: {0} presenta a su nuevo refuerzo." },
            new[] { "É um garoto de 16 anos, com muita vontade. Aqui no {0} ele vai ter a primeira chance.", "He's a 16-year-old kid with lots of drive. Here at {0} he'll get his first chance.", "Es un chico de 16 años con muchas ganas. Aquí en {0} tendrá su primera oportunidad." },
            new[] { "{0}, qual é o seu sonho no futebol?", "{0}, what's your dream in football?", "{0}, ¿cuál es tu sueño en el fútbol?" },
            new[] { "Ajudar o {0} a crescer. E um dia... chegar à seleção.", "Help {0} grow. And one day... make the national team.", "Ayudar a {0} a crecer. Y un día... llegar a la selección." },
            new[] { "Camisa na mão, flashes e um sorriso tímido. A caminhada começa agora.", "Shirt in hand, camera flashes and a shy smile. The journey starts now.", "Camiseta en mano, flashes y una sonrisa tímida. El camino empieza ahora." },
            new[] { "{0} mil torcedores no estádio só para ver a chegada de {1}.", "{0} thousand fans in the stadium just to see {1} arrive.", "{0} mil hinchas en el estadio solo para ver la llegada de {1}." },
            new[] { "Embaixadinhas para a torcida. A arquibancada canta o seu nome.", "Keepy-ups for the fans. The stands sing your name.", "Jueguitos para la afición. La grada canta tu nombre." },
            new[] { "Bem-vindo, {0}! A camisa agora é sua.", "Welcome, {0}! The shirt is yours now.", "¡Bienvenido, {0}! La camiseta ahora es tuya." },
            new[] { "SEU ZÉ", "MR. ZÉ", "DON ZÉ" },
            new[] { "DIRIGENTE", "DIRECTOR", "DIRECTIVO" },
            new[] { "JORNALISTA", "JOURNALIST", "PERIODISTA" },

            // ---------- carreira / jornal ----------
            new[] { "MINHA CARREIRA", "MY CAREER", "MI CARRERA" },
            new[] { "NÚMEROS DA CARREIRA", "CAREER NUMBERS", "NÚMEROS DE LA CARRERA" },
            new[] { "NOTA MÉDIA", "AVG RATING", "NOTA MEDIA" },
            new[] { "MELHOR NOTA", "BEST RATING", "MEJOR NOTA" },
            new[] { "TEMPORADAS", "SEASONS", "TEMPORADAS" },
            new[] { "CLUBES", "CLUBS", "CLUBES" },
            new[] { "TÍTULOS ({0})", "TITLES ({0})", "TÍTULOS ({0})" },
            new[] { "Estante vazia por enquanto... bora mudar isso nesta temporada!", "Empty shelf for now... let's change that this season!", "Vitrina vacía por ahora... ¡cambiemos eso esta temporada!" },
            new[] { "TEMPORADA A TEMPORADA", "SEASON BY SEASON", "TEMPORADA A TEMPORADA" },
            new[] { "CAMPEÃO", "CHAMPIONS", "CAMPEÓN" },
            new[] { "ACESSO", "PROMOTED", "ASCENSO" },
            new[] { "QUEDA", "RELEGATED", "DESCENSO" },
            new[] { "Edição extra", "Extra edition", "Edición extra" },
            new[] { "{0} no jogo de ontem.", "{0} in yesterday's game.", "{0} en el partido de ayer." },
            new[] { "Olha a boa! Saiu no jornal! Isso vale moral.", "Look at that! You made the paper! That's a morale boost.", "¡Mira eso! ¡Saliste en el periódico! Eso da moral." },
            new[] { "Calma, craque. Jornal de hoje embrulha peixe amanhã!", "Easy, champ. Today's paper wraps tomorrow's fish!", "Tranquilo, crack. ¡El diario de hoy envuelve pescado mañana!" },
            new[] { "Tá todo mundo de olho em você!", "Everyone has their eyes on you!", "¡Todos te están mirando!" },
            new[] { "ANÚNCIO RECOMPENSADO", "REWARDED AD", "ANUNCIO CON RECOMPENSA" },
            new[] { "Fechar sem recompensa", "Close without reward", "Cerrar sin recompensa" },
            new[] { "SHOW DE BOLA", "WHAT A SHOW", "UN ESPECTÁCULO" },
            new[] { "{0} FAZ HAT-TRICK!", "{0} SCORES A HAT-TRICK!", "¡{0} HACE UN HAT-TRICK!" },
            new[] { "SAIU O PRIMEIRO!", "THE FIRST ONE IS IN!", "¡LLEGÓ EL PRIMERO!" },
            new[] { "DERRUBOU O LÍDER!", "TOPPLED THE LEADERS!", "¡DERRIBÓ AL LÍDER!" },
            new[] { "{0} DECIDE!", "{0} DECIDES IT!", "¡{0} DECIDE!" },
            new[] { "ATUAÇÃO DE GALA", "A MASTERCLASS", "ACTUACIÓN DE GALA" },
            new[] { "SERVIÇO DE PRIMEIRA", "FIRST-CLASS SERVICE", "SERVICIO DE PRIMERA" },
            new[] { "GOLEADA: {0} x {1}!", "THRASHING: {0}-{1}!", "GOLEADA: {0} x {1}!" },
            new[] { "O GAROTO ESTREOU", "THE KID DEBUTS", "EL CHICO DEBUTÓ" },
            new[] { "NOITE PARA ESQUECER", "A NIGHT TO FORGET", "NOCHE PARA OLVIDAR" },
            new[] { "DIA DE POUCA INSPIRAÇÃO", "AN UNINSPIRED DAY", "DÍA DE POCA INSPIRACIÓN" },
        };

        static Dictionary<string, string[]> _exact;
        static List<(Regex re, string[] tr)> _templates;
        static readonly Dictionary<string, string>[] Cache = { new Dictionary<string, string>(), new Dictionary<string, string>() };
        static readonly Regex Placeholder = new Regex(@"\{(\d)\}");

        static void Init()
        {
            if (_exact != null) return;
            _exact = new Dictionary<string, string[]>();
            _templates = new List<(Regex, string[])>();
            foreach (var row in Table)
            {
                var tr = new[] { row[1], row[2] };
                if (Placeholder.IsMatch(row[0]))
                {
                    string pattern = "^" + Placeholder.Replace(Regex.Escape(row[0]).Replace(@"\{", "{"), "(.+?)") + "$";
                    _templates.Add((new Regex(pattern, RegexOptions.Singleline), tr));
                }
                else _exact[row[0]] = tr;
            }
        }

        /// <summary>Traduz um texto em português para o idioma escolhido (sem tradução = devolve o original).</summary>
        public static string T(string pt)
        {
            if (string.IsNullOrEmpty(pt) || GameSettings.Language == Language.Pt) return pt;
            Init();
            int li = (int)GameSettings.Language - 1;
            var cache = Cache[li];
            if (cache.TryGetValue(pt, out var hit)) return hit;
            string result = Translate(pt, li);
            if (cache.Count < 4000) cache[pt] = result;
            return result;
        }

        static string Translate(string pt, int li)
        {
            if (_exact.TryGetValue(pt, out var t)) return t[li];
            foreach (var (re, tr) in _templates)
            {
                var m = re.Match(pt);
                if (!m.Success) continue;
                string r = tr[li];
                for (int g = 1; g < m.Groups.Count; g++) r = r.Replace("{" + (g - 1) + "}", m.Groups[g].Value);
                return r;
            }
            // texto com várias linhas: traduz linha a linha
            if (pt.IndexOf('\n') >= 0)
            {
                var lines = pt.Split('\n');
                bool any = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    var tl = Translate(lines[i], li);
                    if (tl != lines[i]) any = true;
                    lines[i] = tl;
                }
                if (any) return string.Join("\n", lines);
            }
            return pt;
        }
    }
}
