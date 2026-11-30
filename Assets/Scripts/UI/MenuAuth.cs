using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Firebase.Auth;
using TMPro;
using UnityEngine;

// Main menu: Login / Signup
// On the MenuManager object in the Main Menu scene. Firebase Auth needs an email, so a username
// becomes username@fishtyper.local behind the scenes; players only ever see their username.
public class MenuAuth : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] GameObject mainPanel;      // holds Play, Login, Signup buttons
    [SerializeField] GameObject authPanel;      // holds username, password, submit, back

    [Header("Main panel")]
    [SerializeField] GameObject loginButton;
    [SerializeField] GameObject signupButton;
    [SerializeField] GameObject logoutButton;   // only visible while logged in
    [SerializeField] TMP_Text userText;         // top-right, NOT inside either panel

    [Header("Auth panel")]
    [SerializeField] TMP_InputField usernameField;
    [SerializeField] TMP_InputField passwordField;   // Content Type = Password
    [SerializeField] TMP_Text submitLabel;           // text on the submit button
    [SerializeField] TMP_Text statusText;            // error / progress messages

    const string Domain = "@fishtyper.local";   // placeholder email domain for firebase auth

    bool signupMode, busy, ready;

    // Starts Firebase; if a player is still logged in from last time, skip straight to the logged-in menu
    async void Start()
    {
        mainPanel.SetActive(true);
        authPanel.SetActive(false);
        userText.gameObject.SetActive(false);
        if (logoutButton != null) logoutButton.SetActive(false);

        ready = await FirebaseService.Init();
        if (!ready) { Debug.LogError("Firebase failed to start"); return; }

        // Go straight to the logged-in menu if already logged in prev
        if (FirebaseService.MyUid != null) await ShowLoggedIn();
    }

    // button handlers

    public void OpenLogin() { signupMode = false; OpenAuthPage(); }
    public void OpenSignup() { signupMode = true; OpenAuthPage(); }

    public void Back()
    {
        authPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    // Logout button: sign out and clear PlayerData so the next player starts fresh
    public void Logout()
    {
        FirebaseService.Logout();
        PlayerData.Reset();

        userText.gameObject.SetActive(false);
        if (logoutButton != null) logoutButton.SetActive(false);
        loginButton.SetActive(true);
        signupButton.SetActive(true);

        authPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    // Submit button on the login / sign-up page
    public async void Submit()
    {
        if (busy) return;
        if (!ready) { Status("Still connecting, try again in a second."); return; }

        string name = usernameField.text.Trim();
        string pass = passwordField.text;

        if (!Regex.IsMatch(name, "^[A-Za-z0-9_]{3,16}$"))
        {
            Status("Username: 3-16 letters, numbers or _");
            return;
        }

        busy = true;
        Status(signupMode ? "Creating account..." : "Logging in...");
        try
        {
            string email = name.ToLowerInvariant() + Domain;
            if (signupMode) await FirebaseService.Register(email, pass, name);
            else await FirebaseService.Login(email, pass);

            await ShowLoggedIn();
        }
        catch (Exception e)
        {
            Debug.Log(e);
            Status(Friendly(e));
        }
        busy = false;
    }

    // helpers

    void OpenAuthPage()
    {
        usernameField.text = "";
        passwordField.text = "";
        Status("");
        submitLabel.text = signupMode ? "Create" : "Login";
        mainPanel.SetActive(false);
        authPanel.SetActive(true);
    }

    // Loads the player's saved data into PlayerData and switches the menu to logged-in
    async Task ShowLoggedIn()
    {
        var data = await FirebaseService.GetUser(FirebaseService.MyUid);
        if (data == null) return;

        // Used after login, signup and auto-login. Only loads the first time for this user
        FirebaseService.LoadPlayerData(data);

        userText.text = "User: " + data["username"];
        userText.gameObject.SetActive(true);
        loginButton.SetActive(false);
        signupButton.SetActive(false);
        if (logoutButton != null) logoutButton.SetActive(true);

        authPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    // Turns Firebase errors into short messages for the player
    string Friendly(Exception e)
    {
        if (e.Message == "Username already taken.") return "User already exists.";

        var fe = e as Firebase.FirebaseException ?? e.GetBaseException() as Firebase.FirebaseException;
        if (fe != null)
        {
            switch ((AuthError)fe.ErrorCode)
            {
                case AuthError.EmailAlreadyInUse: return "User already exists.";
                case AuthError.WeakPassword: return "Password must be at least 6 characters.";
                case AuthError.MissingPassword: return "Enter a password.";
                case AuthError.WrongPassword: return "Wrong password.";
                case AuthError.UserNotFound: return "User not found.";
                case AuthError.TooManyRequests: return "Too many attempts, Try again later.";
                case AuthError.NetworkRequestFailed: return "No connection.";
            }
        }
        return signupMode ? "Could not create account." : "Wrong username or password.";
    }

    void Status(string msg) { statusText.text = msg; }
}