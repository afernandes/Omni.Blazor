namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class SpeechToTextButtonExample
{
    private string _transcript = "";

    private void Recognized(Omni.Blazor.Models.SpeechRecognitionResult result)
    {
        if (result.IsFinal) _transcript = result.Transcript;
    }
}
