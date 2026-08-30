using AVFoundation;
using NaturalLanguage;
using Speech;
namespace LangLab;

// https://share.gemini.google/TUxTijn6XLBf

[Register("AppDelegate")]
public class AppDelegate : NSApplicationDelegate
{
	public override void DidFinishLaunching(NSNotification notification)
	{
		Log($"{DateTime.Now.ToShortTimeString()}");

		EnToJa();
	}

	private static void StartMicrophoneTranscription()
	{
		AVAudioEngine audioEngine;
		SFSpeechAudioBufferRecognitionRequest? recognitionRequest;
		SFSpeechRecognitionTask? recognitionTask;
		SFSpeechRecognizer speechRecognizer;

		speechRecognizer = new SFSpeechRecognizer(new NSLocale("en-US"));
		if (speechRecognizer == null || !speechRecognizer.Available)
		{
			Log("Error: Speech recognition is not available.");
			return;
		}

		SFSpeechRecognizer.RequestAuthorization(status =>
		{
			if (status != SFSpeechRecognizerAuthorizationStatus.Authorized)
			{
				Log("Error: Speech recognition authorization was denied.");
				return;
			}

			Log("Speech recognition authorized. Starting microphone transcription...");

			audioEngine = new AVAudioEngine();
			AVAudioInputNode inputNode = audioEngine.InputNode;
			if (inputNode == null)
			{
				Log("Error: Audio input node is null.");
				return;
			}

			recognitionRequest = new SFSpeechAudioBufferRecognitionRequest
			{
				ShouldReportPartialResults = true
			};

			AVAudioFormat recordingFormat = inputNode.GetBusOutputFormat(0);
			inputNode.InstallTapOnBus(0, 1024, recordingFormat, (buffer, when) =>
			{
				recognitionRequest.Append(buffer);
			});

			audioEngine.Prepare();
			bool success = audioEngine.StartAndReturnError(out NSError error);
			if (!success || error != null)
			{
				Log(string.Concat("Audio engine start error: ", error?.LocalizedDescription));
				return;
			}

			recognitionTask = speechRecognizer.GetRecognitionTask(recognitionRequest, (result, error) =>
			{
				if (result != null)
				{
					string transcribedText = result.BestTranscription.FormattedString;
					Log(string.Concat("Live Transcript: ", transcribedText));
				}

				if (error != null || (result != null && result.Final))
				{
					audioEngine.Stop();
					inputNode.RemoveTapOnBus(0);
					recognitionRequest = null;
					recognitionTask = null;
				}
			});
		});
	}

	private static void TranscribeAudioFile()
	{
		NSUrl audioFileUrl = NSUrl.FromFilename("/Users/yuru/Downloads/ElevenLabs_2026-08-27T15_19_45_Jon - Natural Authority (Agent _ Assistant)_pvc_sp91_s82_sb80_se18_b_m2.mp3");
		if (audioFileUrl is null)
		{
			Log("audioFileUrl is null");
			return;
		}
		Log("file ok");
		SFSpeechRecognizer recognizer = new(new NSLocale("en-US"));
		if (recognizer == null || !recognizer.Available)
		{
			Log("Error: Speech recognition is not available on this device.");
			return;
		}
		Log("recognizer ok");

		SFSpeechRecognizer.RequestAuthorization(status =>
		{
			if (status != SFSpeechRecognizerAuthorizationStatus.Authorized)
			{
				Log("Error: Speech recognition authorization was denied.");
				return;
			}

			Log("Speech recognition authorized. Ready to transcribe.");

			// Example: Transcribing an audio file URL
			// NSUrl audioFileUrl = NSUrl.FromFilename("/path/to/audio.wav");
			// TranscribeAudioFile(recognizer, audioFileUrl);

			SFSpeechUrlRecognitionRequest request = new(audioFileUrl)
			{
				ShouldReportPartialResults = false
			};
			recognizer.GetRecognitionTask(request, (result, error) =>
			{
				if (error != null)
				{
					Log(string.Concat("Recognition Error: ", error.LocalizedDescription));
					return;
				}

				if (result != null)
				{
					string transcribedText = result.BestTranscription.FormattedString;
					Log(string.Concat("Transcribed Output: ", transcribedText));
				}
			});
		});
	}

	static void TextToVoice()
	{
		string en = "Hello, this is a test.";
		// string en = "やほやっほーてすとだよん";
		Log($"Input: {en}");

		Log(string.Join("\n", AVSpeechSynthesisVoice.GetSpeechVoices()
			.Where(x => new string[] { "en-US", "ja-JP" }.Contains(x.Language))
			.Select(x => $"{x.Name}: {x.Language} {x.Gender} {x.Identifier}")));
		AVSpeechSynthesizer synthesizer = new();
		synthesizer.SpeakUtterance(new AVSpeechUtterance(en)
		{
			Voice = AVSpeechSynthesisVoice.FromLanguage("en-US")
		});
		Log("Speaked"); // this come before the voice starts
	}

	static void EnToJa()
	{
		// ## need swift とか DllImportとか？ to LangLab
		// NETのmacOS用バインディング（Microsoft.macOS）にはまだAppleの新しい Translation フレームワーク（TranslationSession とか）が用意されてないんだよね。
		// NaturalLanguage フレームワークにあるのは言語判定（NLLanguageRecognizer）やタグ付け（NLTagger）までで、肝心の翻訳機能はまだC#から直接叩けない仕様になってる。
		string en = "Hello, this is a test.";
		Log($"Input: {en}");

		NLLanguageRecognizer recognizer = new();
		recognizer.Process(en);
		Log($"Dominant Language: {recognizer.DominantLanguage}"); // Dominant Language: English
		Log($"Dominant Language Constant: {recognizer.DominantLanguage.GetConstant()}");// Dominant Language Constant: en
		Log(string.Join(", ", NSLocale.PreferredLanguages));// en-JP, ja-JP
	}

	static void Log(string message)
	{
		string path = "/Users/yuru/Projects/Cocoa/LangLab/Log.txt";
		Console.WriteLine(message);
		File.AppendAllText(path, message + Environment.NewLine);
	}
}
