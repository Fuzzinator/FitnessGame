using System;
using TMPro;
using UnityEngine;

public class ErrorReporter : MonoBehaviour
{
    public static ErrorReporter Instance { get; private set; }

    private Application.LogCallback _callback;

    private ES3Settings _settings;

    public bool Suppressed { get; private set; }
    public bool PreventAsking { get; private set; }

    private const string ERRORLOG = "Log.dat";

    private const string ERRORTITLE = "An error has occurred.";

    private const string ErrorBodyRequestSendData =
        "An error has occured that may affect gameplay. Would you like to help improve Shadow BoXR by sending error logs?";

    private const string HasRequestedHelp = "PlayerHasBeenAskedToSendErrorLogs";
    private const string PlayerAgreedToHelp = "PlayerHasAgreedToSendErrorLogs";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(this);
        }
    }

    private void Start()
    {
        _settings = new ES3Settings(ERRORLOG);
        if (ES3.DirectoryExists(_settings))
        {
            ES3.DeleteFile(_settings);
        }

        _callback = (text, stacktrace, logType) =>
        {
            LogMessage(text, stacktrace, logType);
            if (logType is LogType.Log or LogType.Warning)
            {
                return;
            }
            DisplayNotification(text, stacktrace);
            SendErrorLog(text, stacktrace);
        };
        Application.logMessageReceived += _callback;
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= _callback;
    }

    public void LogMessage(string text, string stacktrace, LogType logType)
    {
        ES3.Save(DateTime.Now.ToString("yyyyMMddHHmmss"), $"{logType}: {text}\n{stacktrace}", _settings);
    }

    private void DisplayNotification(string text, string stackTrace)
    {
        // Errors are logged (and sent, if the player opted in) without interrupting play.
        // The only pop-up left is the one-time question about sending logs.
        if (PreventAsking || SettingsManager.GetSetting(HasRequestedHelp, false))
        {
            return;
        }

        var visuals =
            new Notification.NotificationVisuals(ErrorBodyRequestSendData, ERRORTITLE, "Send Logs", "Opt Out", disableUI: true);
        NotificationManager.RequestNotification(visuals, () =>
        {
            SettingsManager.SetSetting(PlayerAgreedToHelp, true);
            SendErrorLog(text, stackTrace);
        }, () =>
        {
            SettingsManager.SetSetting(PlayerAgreedToHelp, false);
        });

        SettingsManager.SetSetting(HasRequestedHelp, true);
    }

    /// <summary>
    /// Suppress Error Reporter from notifying player of an error?
    /// </summary>
    /// <param name="suppressed">Suppress a normal error report</param>
    /// <param name="preventAsking">Suppress asking player to report</param>
    public static void SetSuppressed(bool suppressed, bool preventAsking = false)
    {
        Instance.Suppressed = suppressed;
        Instance.PreventAsking = preventAsking;
    }


    private void SendErrorLog(string log, string stackTrace)
    {
        AzureSqlManager.Instance.TrySendErrorReport(log, stackTrace);
    }
}