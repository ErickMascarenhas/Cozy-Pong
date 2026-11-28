# Cozy Pong

Jogo de pingue-pongue rítmico em realidade virtual para Meta Quest, feito em
Unity 6 (6000.2.10f1). Desenvolvido como Trabalho de Conclusão de Curso na UFAL.

## Pastas

| Pasta | O que é | APK gerado |
|---|---|---|
| `experimento/` | Versão usada no experimento: quatro condições, código de participante e registro em CSV | `com.UFAL.CozyPong` |
| `exposicao/` | Versão de exposição: uma música por pessoa e nenhum dado coletado | `com.UFAL.CozyPong.Expo` |

As duas são o mesmo projeto. A de exposição já vem com o símbolo
`COZYPONG_EXPOSICAO` nos *Scripting Define Symbols* de Android, além de outro
identificador e outro nome. Basta abrir a pasta no Unity Hub e gerar o build
Android (`File > Build Profiles`), ou pela linha de comando:

```
Unity -batchmode -projectPath experimento -executeMethod CozyPongBuild.BuildApk -cozyOutput Builds/CozyPong.apk
```

## O que não está aqui

O repositório só traz o que pode ser redistribuído: código, cenas, prefabs,
beatmaps, modelos próprios e configurações. O material de terceiros abaixo foi
retirado. Sem ele, o projeto abre e compila, mas cenas e prefabs mostram
referências faltando, e as músicas não tocam.

O Unity liga os arquivos pelo GUID do `.meta`. Os `.meta` da fonte, dos efeitos
sonoros e das músicas continuam no repositório: ao recolocar um arquivo com
**exatamente o caminho e o nome** listados, nas duas pastas, a referência volta
sozinha. Os pacotes da Asset Store trazem os próprios `.meta`.

**Pacotes da Unity Asset Store** (importe pelo Package Manager, em *My Assets*):
- `Assets/_Course Library/`: biblioteca do curso *Create with VR* (Unity Learn).
- `Assets/Travis Game Assets/Hit Impact Effects/`: efeitos de impacto.
- `Assets/Oculus Hands Physics/`: mãos físicas com os modelos de mão da Oculus.
- `Assets/Challenges/`: desafios do curso *Create with VR*. Não são usados pelo jogo.

**Fontes** (em `Assets/TextMesh Pro/Resources/Fonts & Materials/`, versões de
demonstração ou de uso pessoal). Coloque o arquivo da fonte e gere de novo os
`SDF*.asset` com o mesmo nome no *Font Asset Creator* do TextMesh Pro:
- `Caffe Lungo DEMO.otf` (`Caffe Lungo DEMO SDF.asset`, `Caffe Lungo DEMO SDF 1.asset`);
- `Simply Olive DEMO.ttf` (`Simply Olive DEMO SDF.asset`, `Simply Olive DEMO SDF 1.asset`);
- `BucklaneScript_PERSONAL_USE_ONLY.otf` (`BucklaneScript_PERSONAL_USE_ONLY SDF.asset`);
- `Daily Vibes.otf` (`Daily Vibes SDF.asset`).

As demais fontes (Liberation Sans, Autour One, Galindo, Special Elite) são
livres (OFL ou Apache) e estão incluídas.

**Efeitos sonoros** (`Assets/My/SFX/`): `bounce1.mp3` a `bounce9.mp3`,
`hi-hat1.mp3` a `hi-hat4.mp3`, `hit1.mp3` a `hit9.mp3`, `miss1.mp3` a
`miss4.mp3` e `snare1.mp3`. A origem não está
registrada, então ficaram fora até ser confirmada.

**Músicas.** São faixas lo-fi dos artistas citados, de uso livre com crédito
nos canais deles, sem licença para redistribuir os arquivos. Baixe cada uma do
artista e salve com o nome abaixo. Os beatmaps (`Assets/Beatmaps/`,
`Assets/Songs/**/*.txt`) e os `.asset` de cada faixa estão no repositório.

- `Assets/Songs/It's Going Down - The Vanished People/The Vanished People - IT'S GOING DOWN.mp3`
- `Assets/Songs/Lofi BG 2.mp3`
- `Assets/Songs/Lofi BG.mp3`
- `Assets/Songs/MP3s/(107 BPM) ABYSS - rexlambo.mp3`
- `Assets/Songs/MP3s/(107 BPM) Alone - Alex Productions.mp3`
- `Assets/Songs/MP3s/(110 BPM) Leaving - AEROHEAD.mp3`
- `Assets/Songs/MP3s/(110 BPM) Warm Horizon - Purrple Cat.mp3`
- `Assets/Songs/MP3s/(114 BPM) STRANDED - PurrpleCat.mp3`
- `Assets/Songs/MP3s/(120 BPM) Helen 2 - Nikos Spiliotis.mp3`
- `Assets/Songs/MP3s/(126 BPM) METEORITES - Purrple Cat.mp3`
- `Assets/Songs/MP3s/(130 BPM) FINE SEEDS - Thomas Gresen.mp3`
- `Assets/Songs/MP3s/(130 BPM) Lullaby - Purrple Cat.mp3`
- `Assets/Songs/MP3s/(130 BPM) SmartToaster  - Herbal Tea.mp3`
- `Assets/Songs/MP3s/(133 BPM) DAYDREAM - KaizanBlu.mp3`
- `Assets/Songs/MP3s/(140 BPM) Lakey Inspired - Blue Boi.mp3`
- `Assets/Songs/MP3s/(140 BPM) Path Of The Fireflies - AERØHEAD.mp3`
- `Assets/Songs/MP3s/(144 BPM) DORILA Y MELLO - Popoi.mp3`
- `Assets/Songs/MP3s/(67 BPM) Resurgence - GhostrifterOfficial.mp3`
- `Assets/Songs/MP3s/(71 BPM) Windy - PurrpleCat.mp3`
- `Assets/Songs/MP3s/(73 BPM) PEACE - Vlad Gluschenko.mp3`
- `Assets/Songs/MP3s/(74 BPM) Eastridge Turnstile - The Loyalist.mp3`
- `Assets/Songs/MP3s/(74 BPM) Faithful Mission - Artificial.Music.mp3`
- `Assets/Songs/MP3s/(75 BPM) Day In Paris - Pyrosion.mp3`
- `Assets/Songs/MP3s/(75 BPM) Distant - GhostrifterOfficial.mp3`
- `Assets/Songs/MP3s/(75 BPM) Miss You - Middle Child.mp3`
- `Assets/Songs/MP3s/(75 BPM) supapao - Can't Fall In Love.mp3`
- `Assets/Songs/MP3s/(77 BPM) REMEMBER - KaizanBlu.mp3`
- `Assets/Songs/MP3s/(78 BPM) Dj Quads - The News.mp3`
- `Assets/Songs/MP3s/(80 BPM) Artificial.Music - addicted.mp3`
- `Assets/Songs/MP3s/(80 BPM) CASTLE - LuKremBo.mp3`
- `Assets/Songs/MP3s/(80 BPM) CELESTIAL GOLD - Artificial.Music.mp3`
- `Assets/Songs/MP3s/(80 BPM) LOST - Rexlambo.mp3`
- `Assets/Songs/MP3s/(81 BPM) HEAVYLIGHT - supapao.mp3`
- `Assets/Songs/MP3s/(83 BPM) SUMMER VIBE - Pold.mp3`
- `Assets/Songs/MP3s/(84 BPM) Don't Lose Heart - Middle Child.mp3`
- `Assets/Songs/MP3s/(85 BPM) Daily Vlog - Alex Productions.mp3`
- `Assets/Songs/MP3s/(85 BPM) Fashion - Alex Productions.mp3`
- `Assets/Songs/MP3s/(85 BPM) Shizuka - AEROHEAD.mp3`
- `Assets/Songs/MP3s/(85 BPM) Way Home - tokyowalker4038.mp3`
- `Assets/Songs/MP3s/(86 BPM) LOST IN THOUGHT - Ghostrifter.mp3`
- `Assets/Songs/MP3s/(87 BPM) 4AM - KaizanBlu.mp3`
- `Assets/Songs/MP3s/(87 BPM) ENDLESS SUMMER - Loxbeats.mp3`
- `Assets/Songs/MP3s/(88 BPM) AFTERGLOW - Tokyo Music Walker.mp3`
- `Assets/Songs/MP3s/(89 BPM) Slowly - Tokyo Music Walker.mp3`
- `Assets/Songs/MP3s/(89 BPM) Your Little Wings - Tokyo Music Walker.mp3`
- `Assets/Songs/MP3s/(90 BPM) BUTTER - LuKremBo.mp3`
- `Assets/Songs/MP3s/(90 BPM) Bedtime After A Coffee - Barradeen.mp3`
- `Assets/Songs/MP3s/(90 BPM) Lost Memories - AERØHEAD.mp3`
- `Assets/Songs/MP3s/(90 BPM) THOSE DAYS WHEN WE WERE HAPPY - Babasmas.mp3`
- `Assets/Songs/MP3s/(90 BPM) Whistle - Alex Productions.mp3`
- `Assets/Songs/MP3s/(91 BPM) After the Rain - Tokyo Music Walker.mp3`
- `Assets/Songs/MP3s/(91 BPM) Colorful Flowers - tokyowalker4038.mp3`
- `Assets/Songs/MP3s/(91 BPM) I'm Falling - Rexlambo.mp3`
- `Assets/Songs/MP3s/(91 BPM) IT'S BEEN A WHILE - Broke In Summer.mp3`
- `Assets/Songs/MP3s/(95 BPM) AETHER - Purrple Cat.mp3`
- `Assets/Songs/MP3s/(96 BPM) Artificial.Music - And So It Begins.mp3`
- `Assets/Songs/MP3s/(97 BPM) DAWN IN TOKYO - tokyowalker4038.mp3`
