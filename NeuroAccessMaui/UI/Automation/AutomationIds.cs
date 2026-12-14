using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NeuroAccessMaui.UI.Automation;

/// <summary>Defines stable technical identities owned by production views and developer chrome.</summary>
/// <remarks>Identifiers describe usage, never localized labels or input values.</remarks>
public static class AutomationIds
{
    /// <summary>Identifies dev button components textbutton sample.</summary>
    /// <remarks>Owner: DevTestPlatform/ProductionAdapters/ProductionScreenAdapter.cs.</remarks>
    public const string DevButtonComponentsTextbuttonSample = "dev_button_components_textbutton_sample";

    /// <summary>Identifies dev input components compositeentry sample.</summary>
    /// <remarks>Owner: DevTestPlatform/ProductionAdapters/ProductionScreenAdapter.cs.</remarks>
    public const string DevInputComponentsCompositeentrySample = "dev_input_components_compositeentry_sample";

    /// <summary>Identifies dev screen platform preview.</summary>
    /// <remarks>Owner: DevTestPlatform/UI/Pages/PreviewPage.xaml.</remarks>
    public const string DevScreenPlatformPreview = "dev_screen_platform_preview";

    /// <summary>Identifies dev label platform preview diagnostics.</summary>
    /// <remarks>Owner: DevTestPlatform/UI/Pages/PreviewPage.xaml.</remarks>
    public const string DevLabelPlatformPreviewDiagnostics = "dev_label_platform_preview_diagnostics";

    /// <summary>Identifies dev button platform preview fullscreen.</summary>
    /// <remarks>Owner: DevTestPlatform/UI/Pages/PreviewPage.xaml.</remarks>
    public const string DevButtonPlatformPreviewFullscreen = "dev_button_platform_preview_fullscreen";

    /// <summary>Identifies dev button platform preview simulate.</summary>
    /// <remarks>Owner: DevTestPlatform/UI/Pages/PreviewPage.xaml.</remarks>
    public const string DevButtonPlatformPreviewSimulate = "dev_button_platform_preview_simulate";

    /// <summary>Identifies dev control platform preview content.</summary>
    /// <remarks>Owner: DevTestPlatform/UI/Pages/PreviewPage.xaml.</remarks>
    public const string DevControlPlatformPreviewContent = "dev_control_platform_preview_content";

    /// <summary>Identifies dev button platform preview back.</summary>
    /// <remarks>Owner: DevTestPlatform/UI/Pages/PreviewPage.xaml.</remarks>
    public const string DevButtonPlatformPreviewBack = "dev_button_platform_preview_back";

    /// <summary>Identifies dev screen platform catalog.</summary>
    /// <remarks>Owner: DevTestPlatform/UI/Pages/CatalogPage.xaml.</remarks>
    public const string DevScreenPlatformCatalog = "dev_screen_platform_catalog";

    /// <summary>Identifies dev input platform catalog search.</summary>
    /// <remarks>Owner: DevTestPlatform/UI/Pages/CatalogPage.xaml.</remarks>
    public const string DevInputPlatformCatalogSearch = "dev_input_platform_catalog_search";

    /// <summary>Identifies dev input platform catalog section.</summary>
    /// <remarks>Owner: DevTestPlatform/UI/Pages/CatalogPage.xaml.</remarks>
    public const string DevInputPlatformCatalogSection = "dev_input_platform_catalog_section";

    /// <summary>Identifies dev input platform catalog category.</summary>
    /// <remarks>Owner: DevTestPlatform/UI/Pages/CatalogPage.xaml.</remarks>
    public const string DevInputPlatformCatalogCategory = "dev_input_platform_catalog_category";

    /// <summary>Identifies dev input platform catalog area.</summary>
    /// <remarks>Owner: DevTestPlatform/UI/Pages/CatalogPage.xaml.</remarks>
    public const string DevInputPlatformCatalogArea = "dev_input_platform_catalog_area";

    /// <summary>Identifies dev input platform catalog subject.</summary>
    /// <remarks>Owner: DevTestPlatform/UI/Pages/CatalogPage.xaml.</remarks>
    public const string DevInputPlatformCatalogSubject = "dev_input_platform_catalog_subject";

    /// <summary>Identifies popup system permission.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Permission/ShowPermissionPopup.xaml.</remarks>
    public const string PopupSystemPermission = "popup_system_permission";

    /// <summary>Identifies button system permission skip.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Permission/ShowPermissionPopup.xaml.</remarks>
    public const string ButtonSystemPermissionSkip = "button_system_permission_skip";

    /// <summary>Identifies popup shared phonecountry.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/SelectPhoneCodePopup.xaml.</remarks>
    public const string PopupSharedPhonecountry = "popup_shared_phonecountry";

    /// <summary>Identifies input shared phonecountry search.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/SelectPhoneCodePopup.xaml.</remarks>
    public const string InputSharedPhonecountrySearch = "input_shared_phonecountry_search";

    /// <summary>Identifies the sheet where the user picks the app's language.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/LanguageSheet.cs.</remarks>
    public const string PopupSettingsLanguage = "popup_settings_language";

    /// <summary>Identifies button media imagecrop rotate.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Utility/Images/ImageCroppingPage.xaml.</remarks>
    public const string ButtonMediaImagecropRotate = "button_media_imagecrop_rotate";

    /// <summary>Identifies screen onboarding root.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/OnboardingPage.xaml.</remarks>
    public const string ScreenOnboardingRoot = "screen_onboarding_root";

    /// <summary>Identifies button onboarding root existingaccount.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/OnboardingPage.xaml.</remarks>
    public const string ButtonOnboardingRootExistingaccount = "button_onboarding_root_existingaccount";

    /// <summary>Identifies button onboarding root back.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/OnboardingPage.xaml.</remarks>
    public const string ButtonOnboardingRootBack = "button_onboarding_root_back";

    /// <summary>Identifies button onboarding root language.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/OnboardingPage.xaml.</remarks>
    public const string ButtonOnboardingRootLanguage = "button_onboarding_root_language";

    /// <summary>Identifies screen onboarding provider.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string ScreenOnboardingProvider = "screen_onboarding_provider";

    /// <summary>Identifies the question over the ways to start on the welcome step, "How do you want to start?".</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string LabelOnboardingProviderTitle = "label_onboarding_provider_title";

    /// <summary>Identifies input onboarding provider invitecode.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string InputOnboardingProviderInvitecode = "input_onboarding_provider_invitecode";

    /// <summary>Identifies button onboarding provider scanqr.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string ButtonOnboardingProviderScanqr = "button_onboarding_provider_scanqr";

    /// <summary>Identifies "I'm new" on the welcome step, which starts sign-up without an invite code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string ButtonOnboardingProviderSelect = "button_onboarding_provider_select";

    /// <summary>Identifies screen onboarding finalize.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/FinalizeStepView.xaml.</remarks>
    public const string ScreenOnboardingFinalize = "screen_onboarding_finalize";

    /// <summary>Identifies label onboarding finalize title.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/FinalizeStepView.xaml.</remarks>
    public const string LabelOnboardingFinalizeTitle = "label_onboarding_finalize_title";

    /// <summary>Identifies button onboarding finalize continue.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/FinalizeStepView.xaml.</remarks>
    public const string ButtonOnboardingFinalizeContinue = "button_onboarding_finalize_continue";

    /// <summary>Identifies screen main home.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ScreenMainHome = "screen_main_home";

    /// <summary>Identifies the cog on Home, which opens Profile and settings.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ButtonMainHomeSettings = "button_main_home_settings";

    /// <summary>Identifies image main home banner.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ImageMainHomeBanner = "image_main_home_banner";

    /// <summary>Identifies the ID card's one button, shown only when there is something to do: Get your Personal ID, Renew, Confirm phone and email, or Apply again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ButtonMainHomeApplyidentity = "button_main_home_applyidentity";

    /// <summary>Identifies screen onboarding account.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/CreateAccountStepView.xaml.</remarks>
    public const string ScreenOnboardingAccount = "screen_onboarding_account";

    /// <summary>Identifies label onboarding account title.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/CreateAccountStepView.xaml.</remarks>
    public const string LabelOnboardingAccountTitle = "label_onboarding_account_title";

    /// <summary>Identifies screen onboarding username.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/NameEntryStepView.xaml.</remarks>
    public const string ScreenOnboardingUsername = "screen_onboarding_username";

    /// <summary>Identifies label onboarding username title.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/NameEntryStepView.xaml.</remarks>
    public const string LabelOnboardingUsernameTitle = "label_onboarding_username_title";

    /// <summary>Identifies input onboarding username value.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/NameEntryStepView.xaml.</remarks>
    public const string InputOnboardingUsernameValue = "input_onboarding_username_value";

    /// <summary>Identifies button onboarding username continue.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/NameEntryStepView.xaml.</remarks>
    public const string ButtonOnboardingUsernameContinue = "button_onboarding_username_continue";

    /// <summary>Identifies screen onboarding phone.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string ScreenOnboardingPhone = "screen_onboarding_phone";

    /// <summary>Identifies label onboarding phone title.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string LabelOnboardingPhoneTitle = "label_onboarding_phone_title";

    /// <summary>Identifies button onboarding phone country.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string ButtonOnboardingPhoneCountry = "button_onboarding_phone_country";

    /// <summary>Identifies input onboarding phone number.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string InputOnboardingPhoneNumber = "input_onboarding_phone_number";

    /// <summary>Identifies button onboarding phone send code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string ButtonOnboardingPhoneSendCode = "button_onboarding_phone_send_code";

    /// <summary>Identifies screen onboarding password.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/DefinePasswordStepView.xaml.</remarks>
    public const string ScreenOnboardingPassword = "screen_onboarding_password";

    /// <summary>Identifies the PIN step title, which sits in the page header in the compact style.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/OnboardingPage.xaml.</remarks>
    public const string LabelOnboardingPasswordTitle = "label_onboarding_password_title";

    /// <summary>Identifies input onboarding password value.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/DefinePasswordStepView.xaml.</remarks>
    public const string InputOnboardingPasswordValue = "input_onboarding_password_value";

    /// <summary>Identifies input onboarding password confirmation.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/DefinePasswordStepView.xaml.</remarks>
    public const string InputOnboardingPasswordConfirmation = "input_onboarding_password_confirmation";

    /// <summary>Identifies button onboarding password keyboard.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/DefinePasswordStepView.xaml.</remarks>
    public const string ButtonOnboardingPasswordKeyboard = "button_onboarding_password_keyboard";

    /// <summary>Identifies button onboarding password create.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/DefinePasswordStepView.xaml.</remarks>
    public const string ButtonOnboardingPasswordCreate = "button_onboarding_password_create";

    /// <summary>Identifies screen onboarding email.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string ScreenOnboardingEmail = "screen_onboarding_email";

    /// <summary>Identifies label onboarding email title.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string LabelOnboardingEmailTitle = "label_onboarding_email_title";

    /// <summary>Identifies input onboarding email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string InputOnboardingEmailAddress = "input_onboarding_email_address";

    /// <summary>Identifies button onboarding email send code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string ButtonOnboardingEmailSendCode = "button_onboarding_email_send_code";

    /// <summary>Identifies button onboarding email resend code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string ButtonOnboardingEmailResendCode = "button_onboarding_email_resend_code";

    /// <summary>Identifies screen onboarding biometrics.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/BiometricsStepView.xaml.</remarks>
    public const string ScreenOnboardingBiometrics = "screen_onboarding_biometrics";

    /// <summary>Identifies label onboarding biometrics title.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/BiometricsStepView.xaml.</remarks>
    public const string LabelOnboardingBiometricsTitle = "label_onboarding_biometrics_title";

    /// <summary>Identifies button onboarding biometrics later.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/BiometricsStepView.xaml.</remarks>
    public const string ButtonOnboardingBiometricsLater = "button_onboarding_biometrics_later";

    /// <summary>Identifies button onboarding biometrics enable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/BiometricsStepView.xaml.</remarks>
    public const string ButtonOnboardingBiometricsEnable = "button_onboarding_biometrics_enable";

    /// <summary>Identifies screen security verifycode.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/VerifyCode/VerifyCodePage.xaml.</remarks>
    public const string ScreenSecurityVerifycode = "screen_security_verifycode";

    /// <summary>Identifies button security verifycode back.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/VerifyCode/VerifyCodePage.xaml.</remarks>
    public const string ButtonSecurityVerifycodeBack = "button_security_verifycode_back";

    /// <summary>Identifies label security verifycode title.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/VerifyCode/VerifyCodePage.xaml.</remarks>
    public const string LabelSecurityVerifycodeTitle = "label_security_verifycode_title";

    /// <summary>Identifies control security verifycode digits.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/VerifyCode/VerifyCodePage.xaml.</remarks>
    public const string ControlSecurityVerifycodeDigits = "control_security_verifycode_digits";

    /// <summary>Identifies input security verifycode value.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/VerifyCode/VerifyCodePage.xaml.</remarks>
    public const string InputSecurityVerifycodeValue = "input_security_verifycode_value";

    /// <summary>Identifies button security verifycode verify.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/VerifyCode/VerifyCodePage.xaml.</remarks>
    public const string ButtonSecurityVerifycodeVerify = "button_security_verifycode_verify";

    /// <summary>Identifies button security verifycode resend.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/VerifyCode/VerifyCodePage.xaml.</remarks>
    public const string ButtonSecurityVerifycodeResend = "button_security_verifycode_resend";

    /// <summary>Namespaces a language's row on the language sheet by the language's code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/LanguageSheet.cs.</remarks>
    public const string ItemSettingsLanguageOption = "item_settings_language_option";

    /// <summary>Identifies item shared phonecountry option.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/SelectPhoneCodePopup.xaml.</remarks>
    public const string ItemSharedPhonecountryOption = "item_shared_phonecountry_option";

    /// <summary>Identifies dev item platform catalog scenario.</summary>
    /// <remarks>Owner: DevTestPlatform/UI/ViewModels/CatalogItemViewModel.cs.</remarks>
    public const string DevItemPlatformCatalogScenario = "dev_item_platform_catalog_scenario";

    /// <summary>Identifies screen main settings.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ScreenMainSettings = "screen_main_settings";

    /// <summary>Identifies label main settings title.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string LabelMainSettingsTitle = "label_main_settings_title";

    /// <summary>Identifies button main settings language.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsLanguage = "button_main_settings_language";

    /// <summary>Identifies button main settings revokeidentity.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsRevokeidentity = "button_main_settings_revokeidentity";

    /// <summary>Identifies button main settings changepassword.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsChangepassword = "button_main_settings_changepassword";

    /// <summary>Identifies popup security password.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Password/CheckPasswordPopup.cs.</remarks>
    public const string PopupSecurityPassword = "popup_security_password";

    /// <summary>Identifies label security password title.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Password/CheckPasswordPopup.cs.</remarks>
    public const string LabelSecurityPasswordTitle = "label_security_password_title";

    /// <summary>Identifies input security password value.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Password/CheckPasswordPopup.cs.</remarks>
    public const string InputSecurityPasswordValue = "input_security_password_value";

    /// <summary>Identifies button security password enter.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Password/CheckPasswordPopup.cs.</remarks>
    public const string ButtonSecurityPasswordEnter = "button_security_password_enter";

    /// <summary>Identifies button security password cancel.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Password/CheckPasswordPopup.cs.</remarks>
    public const string ButtonSecurityPasswordCancel = "button_security_password_cancel";

    /// <summary>Identifies label onboarding password value.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/DefinePasswordStepView.xaml.</remarks>
    public const string LabelOnboardingPasswordValue = "label_onboarding_password_value";

    /// <summary>Identifies label onboarding password confirmation.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/DefinePasswordStepView.xaml.</remarks>
    public const string LabelOnboardingPasswordConfirmation = "label_onboarding_password_confirmation";

    /// <summary>Identifies label onboarding phone number.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string LabelOnboardingPhoneNumber = "label_onboarding_phone_number";

    /// <summary>Identifies label security verifycode digits.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/VerifyCode/VerifyCodePage.xaml.</remarks>
    public const string LabelSecurityVerifycodeDigits = "label_security_verifycode_digits";

    /// <summary>Identifies label system permission title.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Permission/ShowPermissionPopup.xaml.</remarks>
    public const string LabelSystemPermissionTitle = "label_system_permission_title";

    /// <summary>Identifies label system permission description.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Permission/ShowPermissionPopup.xaml.</remarks>
    public const string LabelSystemPermissionDescription = "label_system_permission_description";

    /// <summary>Identifies the shared production identity card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ScreenIdentityCard = "screen_identity_card";

    /// <summary>Identifies the displayed identity lifecycle state.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdentityCard/IdentityCardView.xaml.</remarks>
    public const string LabelIdentityCardState = "label_identity_card_state";

    /// <summary>Identifies the displayed identity friendly name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdentityCard/IdentityCardView.xaml.</remarks>
    public const string LabelIdentityCardName = "label_identity_card_name";

    /// <summary>Identifies closing the identity card through its real navigation command.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardBack = "button_identity_card_back";

    /// <summary>Identifies the identity details scrolling region.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ControlIdentityCardScroll = "control_identity_card_scroll";

    /// <summary>Identifies adding the displayed third-party identity as a contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardAddcontact = "button_identity_card_addcontact";

    /// <summary>Identifies removing the displayed identity from contacts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardRemovecontact = "button_identity_card_removecontact";

    /// <summary>Identifies opening chat with the displayed identity.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardChat = "button_identity_card_chat";

    /// <summary>Namespaces clickable identity field labels by their stable schema key.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string LabelIdentityCardFieldname = "label_identity_card_fieldname";

    /// <summary>Namespaces clickable identity field values by their stable schema key, never their contents.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string LabelIdentityCardFieldvalue = "label_identity_card_fieldvalue";

    /// <summary>Identifies the shared production QR scanner.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ScreenMainQrscan = "screen_main_qrscan";

    /// <summary>Identifies the manual QR entry state of the scanner.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ControlMainQrscanManual = "control_main_qrscan_manual";

    /// <summary>Identifies Enter a code, which opens manual entry.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ButtonMainQrscanManualentry = "button_main_qrscan_manualentry";

    /// <summary>Identifies the real manual QR payload input.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string InputMainQrscanPayload = "input_main_qrscan_payload";

    /// <summary>Identifies the separately rendered manual QR input label.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string LabelMainQrscanPayload = "label_main_qrscan_payload";

    /// <summary>Identifies submitting a manually entered QR payload.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ButtonMainQrscanOpen = "button_main_qrscan_open";

    /// <summary>Identifies the production signature petition screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionSignature/PetitionSignaturePage.xaml.</remarks>
    public const string ScreenPetitionsSignature = "screen_petitions_signature";

    /// <summary>Identifies the localized signature petition title.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionSignature/PetitionSignaturePage.xaml.</remarks>
    public const string LabelPetitionsSignatureTitle = "label_petitions_signature_title";

    /// <summary>Identifies the purpose provided by the real signature request.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionSignature/PetitionSignaturePage.xaml.</remarks>
    public const string LabelPetitionsSignaturePurpose = "label_petitions_signature_purpose";

    /// <summary>Identifies accepting the displayed signature request through production authentication.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionSignature/PetitionSignaturePage.xaml.</remarks>
    public const string ButtonPetitionsSignatureAccept = "button_petitions_signature_accept";

    private static readonly UTF8Encoding keyEncoding = new UTF8Encoding(false, true);
    /// <summary>Identifies the production applications catalogue.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsPage.xaml.</remarks>
    public const string ScreenApplicationsCatalog = "screen_applications_catalog";

    /// <summary>Identifies the localized applications heading.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsPage.xaml.</remarks>
    public const string LabelApplicationsCatalogTitle = "label_applications_catalog_title";

    /// <summary>Identifies the applications list and its current-application header.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsPage.xaml.</remarks>
    public const string ControlApplicationsCatalogScroll = "control_applications_catalog_scroll";

    /// <summary>Identifies the single current application action.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsPage.xaml.</remarks>
    public const string ButtonApplicationsCatalogCurrent = "button_applications_catalog_current";

    /// <summary>Identifies an available server template by its stable item key within the active provider's NeuroAccessKyc node.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsPage.xaml.</remarks>
    public const string ItemApplicationsCatalogTemplate = "item_applications_catalog_template";

    /// <summary>Identifies returning from Applications to Home.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsPage.xaml.</remarks>
    public const string ButtonApplicationsCatalogBack = "button_applications_catalog_back";

    /// <summary>Identifies the production KYC form and summary host.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ScreenKycProcess = "screen_kyc_process_form";

    /// <summary>Identifies the current form scroll viewport.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ControlKycProcessForm = "control_kyc_process_scroll";

    /// <summary>Namespaces form pages by their stable schema ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ControlKycProcessPage = "control_kyc_process_page";

    /// <summary>Namespaces form fields by identity-property mapping or unmapped schema ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string InputKycProcessField = "input_kyc_process_field";

    /// <summary>Identifies the summary scroll viewport.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ControlKycProcessSummary = "control_kyc_process_summary";

    /// <summary>Namespaces summary values by their property mapping.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string LabelKycSummaryValue = "label_kyc_summary_value";

    /// <summary>Identifies forward navigation and submission.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ButtonKycProcessNext = "button_kyc_process_next";

    /// <summary>Identifies going back from the page header of the application form.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ButtonKycProcessBack = "button_kyc_process_back";

    /// <summary>Identifies the KYC photo capture page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProfilePhotoCameraPage.xaml.</remarks>
    public const string ScreenKycCamera = "screen_kyc_camera";

    /// <summary>Identifies the KYC camera shutter.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProfilePhotoCameraPage.xaml.</remarks>
    public const string ButtonKycCameraCapture = "button_kyc_camera_capture";

    /// <summary>Identifies the KYC camera cancel action.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProfilePhotoCameraPage.xaml.</remarks>
    public const string ButtonKycCameraCancel = "button_kyc_camera_cancel";

    /// <summary>Identifies the captured KYC photo shown for review.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProfilePhotoCameraPage.xaml.</remarks>
    public const string ImageKycCameraReview = "image_kyc_camera_review";

    /// <summary>Identifies the KYC camera retake action.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProfilePhotoCameraPage.xaml.</remarks>
    public const string ButtonKycCameraRetake = "button_kyc_camera_retake";

    /// <summary>Identifies the KYC camera accept action.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProfilePhotoCameraPage.xaml.</remarks>
    public const string ButtonKycCameraAccept = "button_kyc_camera_accept";

    /// <summary>Identifies an image field's capture card by its schema key.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/Views/KycImageFieldView.xaml.</remarks>
    public const string ButtonKycImageCapture = "button_kyc_image_capture";

    /// <summary>Identifies an accepted image by its schema field key.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/Views/KycImageFieldView.xaml.</remarks>
    public const string ImageKycFieldPreview = "image_kyc_field_preview";

    /// <summary>Namespaces onboarding by the actual profile state and opaque identity. Set only in automation builds.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UiAutomation/OnboardingPage.Automation.cs.</remarks>
    public const string ControlOnboardingProfileIdentity = "control_onboarding_profile_identity";

    /// <summary>Identifies the production identity-application status page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ScreenKycStatus = "screen_kyc_status";

    /// <summary>Identifies the summary's card that asks to confirm the phone number and email address before sending.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ControlKycProcessContact = "control_kyc_process_contact";

    /// <summary>Identifies the line on the summary's card that says when the phone number and email address were last confirmed.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string LabelKycProcessContact = "label_kyc_process_contact";

    /// <summary>Identifies the page that confirms the phone number and email address with codes before an application is sent.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string ScreenKycConfirmcontact = "screen_kyc_confirmcontact";

    /// <summary>Identifies leaving the confirm page without sending, on the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string ButtonKycConfirmcontactBack = "button_kyc_confirmcontact_back";

    /// <summary>Identifies the title of the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string LabelKycConfirmcontactTitle = "label_kyc_confirmcontact_title";

    /// <summary>Namespaces the code step on the page that confirms the phone number and email address, keyed by phone or email.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string ControlKycConfirmcontactStep = "control_kyc_confirmcontact_step";

    /// <summary>Identifies the line that says where the code was sent, on the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string LabelKycConfirmcontactSentto = "label_kyc_confirmcontact_sentto";

    /// <summary>Identifies the code input on the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string InputKycConfirmcontactCode = "input_kyc_confirmcontact_code";

    /// <summary>Identifies the boxes that show the digits typed, on the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string ControlKycConfirmcontactDigits = "control_kyc_confirmcontact_digits";

    /// <summary>Identifies the line shown while a code is sent, on the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string ControlKycConfirmcontactSending = "control_kyc_confirmcontact_sending";

    /// <summary>Identifies the line shown while a code is checked, on the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string ControlKycConfirmcontactChecking = "control_kyc_confirmcontact_checking";

    /// <summary>Identifies the message that the code is wrong, on the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string LabelKycConfirmcontactWrong = "label_kyc_confirmcontact_wrong";

    /// <summary>Identifies the message that the code expired, on the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string LabelKycConfirmcontactExpired = "label_kyc_confirmcontact_expired";

    /// <summary>Identifies the message that the code could not be checked, on the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string LabelKycConfirmcontactFailed = "label_kyc_confirmcontact_failed";

    /// <summary>Identifies checking the code again after it could not be checked, on the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string ButtonKycConfirmcontactRetry = "button_kyc_confirmcontact_retry";

    /// <summary>Identifies the line that says how long until a new code can be sent, on the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string LabelKycConfirmcontactWait = "label_kyc_confirmcontact_wait";

    /// <summary>Identifies sending a new code, on the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string ButtonKycConfirmcontactResend = "button_kyc_confirmcontact_resend";

    /// <summary>Identifies sending the code again after it could not be sent, on the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string ButtonKycConfirmcontactSend = "button_kyc_confirmcontact_send";

    /// <summary>Identifies the line that says what comes after this code, on the page that confirms the phone number and email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycConfirmContactPage.xaml.</remarks>
    public const string LabelKycConfirmcontactNext = "label_kyc_confirmcontact_next";

    /// <summary>Identifies the heading that says where the application is.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string LabelKycStatusTitle = "label_kyc_status_title";

    /// <summary>Identifies the main action of the application status, which depends on its state.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusOpen = "button_kyc_status_open";

    /// <summary>Identifies closing the application status page, the Close button in its header.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusApplications = "button_kyc_status_applications";

    /// <summary>Identifies the saved contacts, shown as the Contacts tab and as a page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string ScreenContactsList = "screen_contacts_list";

    /// <summary>Identifies the contacts scrolling region.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string ControlContactsListScroll = "control_contacts_list_scroll";

    /// <summary>Identifies returning from the contacts opened as a page. The Contacts tab has none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string ButtonContactsListBack = "button_contacts_list_back";

    /// <summary>Namespaces contact rows by contact card UID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string ItemContactsListContact = "item_contacts_list_contact";

    /// <summary>Identifies adding a contact from the contacts header.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string ButtonContactsListAdd = "button_contacts_list_add";

    /// <summary>Identifies the contacts menu.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string ButtonContactsListMenu = "button_contacts_list_menu";

    /// <summary>Identifies searching the contacts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string InputContactsListSearch = "input_contacts_list_search";

    /// <summary>Identifies scanning a code when picking a contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string ButtonContactsListScan = "button_contacts_list_scan";

    /// <summary>Identifies picking no one in particular.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string ButtonContactsListAnonymous = "button_contacts_list_anonymous";

    /// <summary>Identifies the user's own row at the top of the contacts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string ItemContactsListMe = "item_contacts_list_me";

    /// <summary>Namespaces contact request rows by the requester's chat address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string ItemContactsListRequest = "item_contacts_list_request";

    /// <summary>Identifies adding a contact when the contacts list is empty.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string ButtonContactsListEmptyAdd = "button_contacts_list_emptyadd";

    /// <summary>Identifies the chat page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ScreenContactsChat = "screen_contacts_chat";

    /// <summary>Namespaces the chat heading by the chat address of the person or group the chat is with.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string LabelContactsChatPeer = "label_contacts_chat_peer";

    /// <summary>Identifies the message editor.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string InputContactsChatMessage = "input_contacts_chat_message";

    /// <summary>Identifies sending a message.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatSend = "button_contacts_chat_send";

    /// <summary>Identifies returning from chat.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatBack = "button_contacts_chat_back";

    /// <summary>Identifies the chat history scrolling region.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ControlContactsChatScroll = "control_contacts_chat_scroll";

    /// <summary>Namespaces sent message bubbles by the message's persisted object ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ItemContactsChatSent = "item_contacts_chat_sent";

    /// <summary>Namespaces received message bubbles by the message's persisted object ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ItemContactsChatReceived = "item_contacts_chat_received";

    /// <summary>Identifies an identity access petition.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionIdentity/PetitionIdentityPage.xaml.</remarks>
    public const string ScreenPetitionsIdentity = "screen_petitions_identity";

    /// <summary>Identifies the petition identity state.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionIdentity/PetitionIdentityPage.xaml.</remarks>
    public const string LabelPetitionsIdentityState = "label_petitions_identity_state";

    /// <summary>Identifies accepting an identity petition.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionIdentity/PetitionIdentityPage.xaml.</remarks>
    public const string ButtonPetitionsIdentityAccept = "button_petitions_identity_accept";

    /// <summary>Identifies returning from an identity petition.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionIdentity/PetitionIdentityPage.xaml.</remarks>
    public const string ButtonPetitionsIdentityBack = "button_petitions_identity_back";

    /// <summary>Identifies the notification list.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ScreenMainNotifications = "screen_main_notifications";

    /// <summary>Identifies opening Home notifications.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ButtonMainHomeNotifications = "button_main_home_notifications";

    /// <summary>Identifies the main page that hosts the tabs, the connection bar and the tab bar.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/MainPage.xaml.</remarks>
    public const string ScreenMainTabs = "screen_main_tabs";

    /// <summary>Identifies the connection bar above the tabs.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/MainPage.xaml.</remarks>
    public const string ControlMainTabsConnection = "control_main_tabs_connection";

    /// <summary>Identifies the connection bar's action that tries to reach the server again now.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/MainPage.xaml.</remarks>
    public const string ButtonMainTabsRetry = "button_main_tabs_retry";

    /// <summary>Identifies the Home tab.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/MainViewModel.cs.</remarks>
    public const string ButtonMainTabsHome = "button_main_tabs_home";

    /// <summary>Identifies the Wallet tab.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/MainViewModel.cs.</remarks>
    public const string ButtonMainTabsWallet = "button_main_tabs_wallet";

    /// <summary>Identifies the Scan tab, which opens the scanner.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/MainViewModel.cs.</remarks>
    public const string ButtonMainTabsScan = "button_main_tabs_scan";

    /// <summary>Identifies the Chats tab.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/MainViewModel.cs.</remarks>
    public const string ButtonMainTabsChats = "button_main_tabs_chats";

    /// <summary>Identifies closing a bottom sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/BottomSheetPopup.cs.</remarks>
    public const string ButtonSharedSheetClose = "button_shared_sheet_close";

    /// <summary>Identifies the app's own alert, the sheet that asks a question, confirms an action, or tells of an error or a notice.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Alerts/AlertSheet.cs.</remarks>
    public const string PopupSharedAlert = "popup_shared_alert";

    /// <summary>Identifies the title of the app's own alert.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Alerts/AlertSheet.cs.</remarks>
    public const string LabelSharedAlertTitle = "label_shared_alert_title";

    /// <summary>Identifies the lines below the title of the app's own alert.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Alerts/AlertSheet.cs.</remarks>
    public const string LabelSharedAlertMessage = "label_shared_alert_message";

    /// <summary>Identifies the card below the text of the app's own alert, such as the link it asks about.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Alerts/AlertSheet.cs.</remarks>
    public const string LabelSharedAlertDetail = "label_shared_alert_detail";

    /// <summary>Identifies the field of the app's own alert that asks the user to type an answer.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Alerts/AlertSheet.cs.</remarks>
    public const string InputSharedAlertText = "input_shared_alert_text";

    /// <summary>Identifies the main action of the app's own alert.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Alerts/AlertSheet.cs.</remarks>
    public const string ButtonSharedAlertAccept = "button_shared_alert_accept";

    /// <summary>Identifies the button that closes the app's own alert without its main action.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Alerts/AlertSheet.cs.</remarks>
    public const string ButtonSharedAlertCancel = "button_shared_alert_cancel";

    /// <summary>Identifies copying the technical text of an error for support, on the app's own alert.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Alerts/AlertSheet.cs.</remarks>
    public const string ButtonSharedAlertCopydetails = "button_shared_alert_copydetails";

    /// <summary>Identifies the words of the short note that something was done or copied.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Controls/Toasts/DoneToastView.cs.</remarks>
    public const string LabelSharedToastDone = "label_shared_toast_done";

    /// <summary>Identifies the sheet with the ways to add a contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/AddContactPopup.cs.</remarks>
    public const string PopupContactsAdd = "popup_contacts_add";

    /// <summary>Identifies scanning a contact's code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/AddContactPopup.cs.</remarks>
    public const string ButtonContactsAddScan = "button_contacts_add_scan";

    /// <summary>Identifies showing the user's own code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/AddContactPopup.cs.</remarks>
    public const string ButtonContactsAddShowcode = "button_contacts_add_showcode";

    /// <summary>Identifies importing a contact file.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/AddContactPopup.cs.</remarks>
    public const string ButtonContactsAddImport = "button_contacts_add_import";

    /// <summary>Identifies typing a contact in.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/AddContactPopup.cs.</remarks>
    public const string ButtonContactsAddTypein = "button_contacts_add_typein";

    /// <summary>Identifies the contacts menu sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/ContactsMenuPopup.cs.</remarks>
    public const string PopupContactsMenu = "popup_contacts_menu";

    /// <summary>Identifies importing contacts from the menu.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/ContactsMenuPopup.cs.</remarks>
    public const string ButtonContactsMenuImport = "button_contacts_menu_import";

    /// <summary>Identifies exporting contacts from the menu.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/ContactsMenuPopup.cs.</remarks>
    public const string ButtonContactsMenuExport = "button_contacts_menu_export";

    /// <summary>Identifies showing blocked people from the menu.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/ContactsMenuPopup.cs.</remarks>
    public const string ButtonContactsMenuBlocked = "button_contacts_menu_blocked";

    /// <summary>Identifies opening the contacts backup from the menu.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/ContactsMenuPopup.cs.</remarks>
    public const string ButtonContactsMenuBackup = "button_contacts_menu_backup";

    /// <summary>Identifies the sheet with a contact request.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/ContactRequestPopup.cs.</remarks>
    public const string PopupContactsRequest = "popup_contacts_request";

    /// <summary>Identifies the requester's verified ID chip.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/ContactRequestPopup.cs.</remarks>
    public const string LabelContactsRequestVerified = "label_contacts_request_verified";

    /// <summary>Identifies accepting a contact request.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/ContactRequestPopup.cs.</remarks>
    public const string ButtonContactsRequestAccept = "button_contacts_request_accept";

    /// <summary>Identifies blocking or reporting the requester.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/ContactRequestPopup.cs.</remarks>
    public const string ButtonContactsRequestBlock = "button_contacts_request_block";

    /// <summary>Identifies the sheet for blocking or reporting someone.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/BlockOrReportPopup.cs.</remarks>
    public const string PopupContactsBlock = "popup_contacts_block";

    /// <summary>Identifies blocking without a report.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/BlockOrReportPopup.cs.</remarks>
    public const string ButtonContactsBlockBlock = "button_contacts_block_block";

    /// <summary>Identifies blocking and reporting spam.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/BlockOrReportPopup.cs.</remarks>
    public const string ButtonContactsBlockSpam = "button_contacts_block_spam";

    /// <summary>Identifies blocking and reporting abuse.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/BlockOrReportPopup.cs.</remarks>
    public const string ButtonContactsBlockAbuse = "button_contacts_block_abuse";

    /// <summary>Identifies blocking and reporting something else.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Contacts/BlockOrReportPopup.cs.</remarks>
    public const string ButtonContactsBlockOther = "button_contacts_block_other";

    /// <summary>Identifies a contact's card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ScreenContactsCard = "screen_contacts_card";

    /// <summary>Identifies the contact card's scrolling region.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ControlContactsCardScroll = "control_contacts_card_scroll";

    /// <summary>Identifies returning from a contact card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ButtonContactsCardBack = "button_contacts_card_back";

    /// <summary>Identifies editing the contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ButtonContactsCardEdit = "button_contacts_card_edit";

    /// <summary>Identifies the contact's name on the card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string LabelContactsCardName = "label_contacts_card_name";

    /// <summary>Identifies the contact's verified ID chip.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string LabelContactsCardVerified = "label_contacts_card_verified";

    /// <summary>Identifies the contact's online status chip.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string LabelContactsCardPresence = "label_contacts_card_presence";

    /// <summary>Identifies the blocked chip on a contact card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string LabelContactsCardBlocked = "label_contacts_card_blocked";

    /// <summary>Identifies opening the chat with the contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ButtonContactsCardMessage = "button_contacts_card_message";

    /// <summary>Identifies paying the contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ButtonContactsCardPay = "button_contacts_card_pay";

    /// <summary>Identifies starting a contract from a contact card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ButtonContactsCardContract = "button_contacts_card_contract";

    /// <summary>Identifies sharing the contact as a file.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ButtonContactsCardShare = "button_contacts_card_share";

    /// <summary>Identifies the switch for seeing when the contact is online.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string InputContactsCardSeesonline = "input_contacts_card_seesonline";

    /// <summary>Identifies the switch for letting the contact see when the user is online.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string InputContactsCardLetsseeonline = "input_contacts_card_letsseeonline";

    /// <summary>Identifies opening the groups shared with the contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ButtonContactsCardGroups = "button_contacts_card_groups";

    /// <summary>Identifies showing or hiding the contact's technical details.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ButtonContactsCardTechnical = "button_contacts_card_technical";

    /// <summary>Identifies the contact's chat address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string LabelContactsCardChataddress = "label_contacts_card_chataddress";

    /// <summary>Identifies copying the contact's chat address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ButtonContactsCardCopyaddress = "button_contacts_card_copyaddress";

    /// <summary>Identifies the contact's ID number.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string LabelContactsCardLegalid = "label_contacts_card_legalid";

    /// <summary>Identifies copying the contact's ID number.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ButtonContactsCardCopyid = "button_contacts_card_copyid";

    /// <summary>Identifies blocking or unblocking the contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ButtonContactsCardBlock = "button_contacts_card_block";

    /// <summary>Identifies removing the contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ButtonContactsCardRemove = "button_contacts_card_remove";

    /// <summary>Identifies the contacts backup page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactsBackup/BackupPage.xaml.</remarks>
    public const string ScreenContactsBackup = "screen_contacts_backup";

    /// <summary>Identifies returning from the contacts backup.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactsBackup/BackupPage.xaml.</remarks>
    public const string ButtonContactsBackupBack = "button_contacts_backup_back";

    /// <summary>Identifies the switch that turns the contacts backup on.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactsBackup/BackupPage.xaml.</remarks>
    public const string InputContactsBackupEnabled = "input_contacts_backup_enabled";

    /// <summary>Identifies backing the contacts up now.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactsBackup/BackupPage.xaml.</remarks>
    public const string ButtonContactsBackupNow = "button_contacts_backup_now";

    /// <summary>Identifies what the contacts backup holds.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactsBackup/BackupPage.xaml.</remarks>
    public const string LabelContactsBackupStatus = "label_contacts_backup_status";

    /// <summary>Identifies restoring the contacts backup.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactsBackup/BackupPage.xaml.</remarks>
    public const string ButtonContactsBackupRestore = "button_contacts_backup_restore";

    /// <summary>Identifies deleting the contacts backup.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactsBackup/BackupPage.xaml.</remarks>
    public const string ButtonContactsBackupDelete = "button_contacts_backup_delete";

    /// <summary>Identifies the page that edits or adds a contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string ScreenContactsEdit = "screen_contacts_edit";

    /// <summary>Identifies returning from editing a contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string ButtonContactsEditBack = "button_contacts_edit_back";

    /// <summary>Identifies saving the contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string ButtonContactsEditSave = "button_contacts_edit_save";

    /// <summary>Identifies a new contact's chat address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string InputContactsEditChataddress = "input_contacts_edit_chataddress";

    /// <summary>Identifies the contact's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string InputContactsEditName = "input_contacts_edit_name";

    /// <summary>Identifies adding a phone number.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string ButtonContactsEditAddphone = "button_contacts_edit_addphone";

    /// <summary>Identifies adding an email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string ButtonContactsEditAddemail = "button_contacts_edit_addemail";

    /// <summary>Namespaces the rows of contact details on a contact card by an opaque per-row key.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/ContactCard/ContactCardPage.xaml.</remarks>
    public const string ItemContactsCardDetail = "item_contacts_card_detail";

    /// <summary>Namespaces a contact's phone number fields by an opaque per-field key.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string InputContactsEditPhone = "input_contacts_edit_phone";

    /// <summary>Namespaces removing a phone number by an opaque per-field key.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string ButtonContactsEditRemovephone = "button_contacts_edit_removephone";

    /// <summary>Namespaces a contact's email address fields by an opaque per-field key.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string InputContactsEditEmail = "input_contacts_edit_email";

    /// <summary>Namespaces removing an email address by an opaque per-field key.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string ButtonContactsEditRemoveemail = "button_contacts_edit_removeemail";

    /// <summary>Identifies the contact's street.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string InputContactsEditStreet = "input_contacts_edit_street";

    /// <summary>Identifies the contact's postal code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string InputContactsEditPostalcode = "input_contacts_edit_postalcode";

    /// <summary>Identifies the contact's city.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string InputContactsEditCity = "input_contacts_edit_city";

    /// <summary>Identifies the contact's country.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string InputContactsEditCountry = "input_contacts_edit_country";

    /// <summary>Identifies the contact's organization.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string InputContactsEditOrganization = "input_contacts_edit_organization";

    /// <summary>Identifies the contact's role.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string InputContactsEditRole = "input_contacts_edit_role";

    /// <summary>Identifies the contact's birthday.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string InputContactsEditBirthday = "input_contacts_edit_birthday";

    /// <summary>Identifies the contact's labels.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string InputContactsEditLabels = "input_contacts_edit_labels";

    /// <summary>Identifies the user's notes about the contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/EditContact/EditContactPage.xaml.</remarks>
    public const string InputContactsEditNotes = "input_contacts_edit_notes";

    /// <summary>Identifies the page that exports contacts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Export/ExportContactsPage.xaml.</remarks>
    public const string ScreenContactsExport = "screen_contacts_export";

    /// <summary>Identifies returning from exporting contacts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Export/ExportContactsPage.xaml.</remarks>
    public const string ButtonContactsExportBack = "button_contacts_export_back";

    /// <summary>Identifies choosing all contacts or none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Export/ExportContactsPage.xaml.</remarks>
    public const string ButtonContactsExportSelectall = "button_contacts_export_selectall";

    /// <summary>Identifies the export page's scrolling region.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Export/ExportContactsPage.xaml.</remarks>
    public const string ControlContactsExportScroll = "control_contacts_export_scroll";

    /// <summary>Identifies the switch that includes photos in the export.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Export/ExportContactsPage.xaml.</remarks>
    public const string InputContactsExportPhotos = "input_contacts_export_photos";

    /// <summary>Identifies the switch that includes notes in the export.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Export/ExportContactsPage.xaml.</remarks>
    public const string InputContactsExportNotes = "input_contacts_export_notes";

    /// <summary>Identifies the switch that includes labels in the export.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Export/ExportContactsPage.xaml.</remarks>
    public const string InputContactsExportLabels = "input_contacts_export_labels";

    /// <summary>Identifies the switch that includes legal ID references in the export.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Export/ExportContactsPage.xaml.</remarks>
    public const string InputContactsExportLegalId = "input_contacts_export_legal_id";

    /// <summary>Namespaces contacts to export by contact card UID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Export/ExportContactsPage.xaml.</remarks>
    public const string ItemContactsExportContact = "item_contacts_export_contact";

    /// <summary>Identifies the note that there are no contacts to export.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Export/ExportContactsPage.xaml.</remarks>
    public const string LabelContactsExportEmpty = "label_contacts_export_empty";

    /// <summary>Identifies sharing the exported contacts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Export/ExportContactsPage.xaml.</remarks>
    public const string ButtonContactsExportShare = "button_contacts_export_share";

    /// <summary>Identifies the page that imports a contact file.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Import/ImportContactsPage.xaml.</remarks>
    public const string ScreenContactsImport = "screen_contacts_import";

    /// <summary>Identifies returning from importing contacts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Import/ImportContactsPage.xaml.</remarks>
    public const string ButtonContactsImportBack = "button_contacts_import_back";

    /// <summary>Identifies the import page's scrolling region.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Import/ImportContactsPage.xaml.</remarks>
    public const string ControlContactsImportScroll = "control_contacts_import_scroll";

    /// <summary>Identifies how many cards the file has.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Import/ImportContactsPage.xaml.</remarks>
    public const string LabelContactsImportFound = "label_contacts_import_found";

    /// <summary>Identifies the note about cards that were skipped.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Import/ImportContactsPage.xaml.</remarks>
    public const string LabelContactsImportSkipped = "label_contacts_import_skipped";

    /// <summary>Namespaces cards to import by the card UID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Import/ImportContactsPage.xaml.</remarks>
    public const string ItemContactsImportCard = "item_contacts_import_card";

    /// <summary>Identifies importing the chosen cards.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Import/ImportContactsPage.xaml.</remarks>
    public const string ButtonContactsImportImport = "button_contacts_import_import";

    /// <summary>Identifies the user's own card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyCard/MyCardPage.xaml.</remarks>
    public const string ScreenContactsMycard = "screen_contacts_mycard";

    /// <summary>Identifies returning from the user's own card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyCard/MyCardPage.xaml.</remarks>
    public const string ButtonContactsMycardBack = "button_contacts_mycard_back";

    /// <summary>Identifies saving the user's own card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyCard/MyCardPage.xaml.</remarks>
    public const string ButtonContactsMycardSave = "button_contacts_mycard_save";

    /// <summary>Identifies the name others see.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyCard/MyCardPage.xaml.</remarks>
    public const string InputContactsMycardName = "input_contacts_mycard_name";

    /// <summary>Identifies choosing a photo.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyCard/MyCardPage.xaml.</remarks>
    public const string ButtonContactsMycardChoosephoto = "button_contacts_mycard_choosephoto";

    /// <summary>Identifies taking a photo.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyCard/MyCardPage.xaml.</remarks>
    public const string ButtonContactsMycardTakephoto = "button_contacts_mycard_takephoto";

    /// <summary>Identifies using the photo in the user's ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyCard/MyCardPage.xaml.</remarks>
    public const string ButtonContactsMycardIdphoto = "button_contacts_mycard_idphoto";

    /// <summary>Identifies removing the photo.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyCard/MyCardPage.xaml.</remarks>
    public const string ButtonContactsMycardRemovephoto = "button_contacts_mycard_removephoto";

    /// <summary>Identifies the switch that shares the name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyCard/MyCardPage.xaml.</remarks>
    public const string InputContactsMycardSharename = "input_contacts_mycard_sharename";

    /// <summary>Identifies the switch that shares the photo.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyCard/MyCardPage.xaml.</remarks>
    public const string InputContactsMycardSharephoto = "input_contacts_mycard_sharephoto";

    /// <summary>Identifies showing the user's ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyCard/MyCardPage.xaml.</remarks>
    public const string ButtonContactsMycardMyid = "button_contacts_mycard_myid";

    /// <summary>Identifies the Chats tab.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Chats/ChatsPage.xaml.</remarks>
    public const string ScreenMainChats = "screen_main_chats";

    /// <summary>Identifies starting a new chat or group.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Chats/ChatsPage.xaml.</remarks>
    public const string ButtonMainChatsNew = "button_main_chats_new";

    /// <summary>Identifies the chats' scrolling region.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Chats/ChatsPage.xaml.</remarks>
    public const string ControlMainChatsScroll = "control_main_chats_scroll";

    /// <summary>Identifies searching the chats.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Chats/ChatsPage.xaml.</remarks>
    public const string InputMainChatsSearch = "input_main_chats_search";

    /// <summary>Identifies showing all chats.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Chats/ChatsPage.xaml.</remarks>
    public const string ButtonMainChatsAll = "button_main_chats_all";

    /// <summary>Identifies showing only unread chats.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Chats/ChatsPage.xaml.</remarks>
    public const string ButtonMainChatsUnread = "button_main_chats_unread";

    /// <summary>Identifies showing only groups' chats.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Chats/ChatsPage.xaml.</remarks>
    public const string ButtonMainChatsGroups = "button_main_chats_groups";

    /// <summary>Namespaces declining group invites by group address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Chats/ChatsPage.xaml.</remarks>
    public const string ButtonMainChatsDecline = "button_main_chats_decline";

    /// <summary>Namespaces joining invited groups by group address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Chats/ChatsPage.xaml.</remarks>
    public const string ButtonMainChatsJoin = "button_main_chats_join";

    /// <summary>Namespaces contact request rows in Chats by the requester's chat address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Chats/ChatsPage.xaml.</remarks>
    public const string ItemMainChatsRequest = "item_main_chats_request";

    /// <summary>Identifies why no chats are shown.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Chats/ChatsPage.xaml.</remarks>
    public const string LabelMainChatsEmpty = "label_main_chats_empty";

    /// <summary>Identifies starting a chat when there are none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Chats/ChatsPage.xaml.</remarks>
    public const string ButtonMainChatsEmptyNew = "button_main_chats_empty_new";

    /// <summary>Namespaces chat rows by the conversation's chat address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Chats/ChatsPage.xaml.</remarks>
    public const string ItemMainChatsChat = "item_main_chats_chat";

    /// <summary>Identifies the sheet of what can be done with a chat.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Chats/ChatActionsPopup.cs.</remarks>
    public const string PopupChatsActions = "popup_chats_actions";

    /// <summary>Identifies pinning or unpinning a chat.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Chats/ChatActionsPopup.cs.</remarks>
    public const string ButtonChatsActionsPin = "button_chats_actions_pin";

    /// <summary>Identifies muting or unmuting a chat.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Chats/ChatActionsPopup.cs.</remarks>
    public const string ButtonChatsActionsMute = "button_chats_actions_mute";

    /// <summary>Identifies marking a chat as read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Chats/ChatActionsPopup.cs.</remarks>
    public const string ButtonChatsActionsRead = "button_chats_actions_read";

    /// <summary>Identifies deleting a chat from the phone.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Chats/ChatActionsPopup.cs.</remarks>
    public const string ButtonChatsActionsDelete = "button_chats_actions_delete";

    /// <summary>Identifies the sheet for a new chat or group.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Chats/NewChatPopup.cs.</remarks>
    public const string PopupChatsNew = "popup_chats_new";

    /// <summary>Identifies starting a chat with one person.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Chats/NewChatPopup.cs.</remarks>
    public const string ButtonChatsNewChat = "button_chats_new_chat";

    /// <summary>Identifies making a group.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Chats/NewChatPopup.cs.</remarks>
    public const string ButtonChatsNewGroup = "button_chats_new_group";

    /// <summary>Identifies opening the chat partner's card from the chat header.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatPeer = "button_contacts_chat_peer";

    /// <summary>Identifies whether the chat partner is online or writing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string LabelContactsChatStatus = "label_contacts_chat_status";

    /// <summary>Identifies the note that the chat has no messages.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string LabelContactsChatEmpty = "label_contacts_chat_empty";

    /// <summary>Identifies the note at the top of a chat that says older messages are loading; absent while none load.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string LabelContactsChatLoadingolder = "label_contacts_chat_loadingolder";

    /// <summary>Identifies going to the latest message.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatLatest = "button_contacts_chat_latest";

    /// <summary>Identifies cancelling a reply or a correction.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatCancelcontext = "button_contacts_chat_cancelcontext";

    /// <summary>Identifies opening or closing what can be shared.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatAttach = "button_contacts_chat_attach";

    /// <summary>Identifies showing or hiding the formatting bar.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatFormat = "button_contacts_chat_format";

    /// <summary>Identifies bold formatting.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatFormatBold = "button_contacts_chat_format_bold";

    /// <summary>Identifies italic formatting.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatFormatItalic = "button_contacts_chat_format_italic";

    /// <summary>Identifies strikethrough formatting.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatFormatStrike = "button_contacts_chat_format_strike";

    /// <summary>Identifies code formatting.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatFormatCode = "button_contacts_chat_format_code";

    /// <summary>Identifies adding a link.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatFormatLink = "button_contacts_chat_format_link";

    /// <summary>Identifies a bulleted list.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatFormatBullets = "button_contacts_chat_format_bullets";

    /// <summary>Identifies a numbered list.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatFormatNumbers = "button_contacts_chat_format_numbers";

    /// <summary>Identifies a quote.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatFormatQuote = "button_contacts_chat_format_quote";

    /// <summary>Identifies a code block.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatFormatCodeblock = "button_contacts_chat_format_codeblock";

    /// <summary>Identifies what can be shared in the chat.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ControlContactsChatShare = "control_contacts_chat_share";

    /// <summary>Identifies sharing photos.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatSharePhotos = "button_contacts_chat_share_photos";

    /// <summary>Identifies sharing a photo from the camera.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatShareCamera = "button_contacts_chat_share_camera";

    /// <summary>Identifies sharing a contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatShareContact = "button_contacts_chat_share_contact";

    /// <summary>Identifies sharing the user's ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatShareMyid = "button_contacts_chat_share_myid";

    /// <summary>Identifies sharing a contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatShareContract = "button_contacts_chat_share_contract";

    /// <summary>Identifies sharing a payment.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatSharePayment = "button_contacts_chat_share_payment";

    /// <summary>Identifies sharing a token.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatShareToken = "button_contacts_chat_share_token";

    /// <summary>Identifies sharing a thing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatShareThing = "button_contacts_chat_share_thing";

    /// <summary>Identifies the menu of a message.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ControlContactsChatMenu = "control_contacts_chat_menu";

    /// <summary>Identifies when a message was sent, delivered or received.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string LabelContactsChatMenuInfo = "label_contacts_chat_menu_info";

    /// <summary>Identifies replying to a message.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatMenuReply = "button_contacts_chat_menu_reply";

    /// <summary>Identifies copying a message.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatMenuCopy = "button_contacts_chat_menu_copy";

    /// <summary>Identifies correcting a message.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatMenuEdit = "button_contacts_chat_menu_edit";

    /// <summary>Identifies forwarding a message.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatMenuForward = "button_contacts_chat_menu_forward";

    /// <summary>Identifies deleting a message from the phone.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/Chat/ChatPage.xaml.</remarks>
    public const string ButtonContactsChatMenuDelete = "button_contacts_chat_menu_delete";

    /// <summary>Identifies a group's page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string ScreenGroupsInfo = "screen_groups_info";

    /// <summary>Identifies returning from a group's page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string ButtonGroupsInfoBack = "button_groups_info_back";

    /// <summary>Identifies editing the group.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string ButtonGroupsInfoEdit = "button_groups_info_edit";

    /// <summary>Identifies the note that the group is not on the phone.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string LabelGroupsInfoNotfound = "label_groups_info_notfound";

    /// <summary>Identifies the group's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string LabelGroupsInfoName = "label_groups_info_name";

    /// <summary>Identifies the user's role in the group.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string LabelGroupsInfoRole = "label_groups_info_role";

    /// <summary>Identifies the note that the user has left the group.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string LabelGroupsInfoLeft = "label_groups_info_left";

    /// <summary>Identifies adding people to the group.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string ButtonGroupsInfoAdd = "button_groups_info_add";

    /// <summary>Identifies sharing the group's invite link.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string ButtonGroupsInfoLink = "button_groups_info_link";

    /// <summary>Identifies muting or unmuting the group.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string ButtonGroupsInfoMute = "button_groups_info_mute";

    /// <summary>Namespaces group members by chat address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string ItemGroupsInfoMember = "item_groups_info_member";

    /// <summary>Namespaces adding group members to the contacts by chat address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string ButtonGroupsInfoAddcontact = "button_groups_info_addcontact";

    /// <summary>Identifies changing the user's name in the group.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string ButtonGroupsInfoMyname = "button_groups_info_myname";

    /// <summary>Identifies the switch for the group's notifications.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string InputGroupsInfoNotifications = "input_groups_info_notifications";

    /// <summary>Identifies the switch that lets members add people.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string InputGroupsInfoMemberscanadd = "input_groups_info_memberscanadd";

    /// <summary>Identifies leaving the group.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string ButtonGroupsInfoLeave = "button_groups_info_leave";

    /// <summary>Identifies deleting the group for everyone.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/GroupInfo/GroupInfoPage.xaml.</remarks>
    public const string ButtonGroupsInfoDelete = "button_groups_info_delete";

    /// <summary>Identifies the page that makes a group or adds people to it.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/NewGroup/NewGroupPage.xaml.</remarks>
    public const string ScreenGroupsNew = "screen_groups_new";

    /// <summary>Identifies returning from making a group.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/NewGroup/NewGroupPage.xaml.</remarks>
    public const string ButtonGroupsNewBack = "button_groups_new_back";

    /// <summary>Identifies the new group page's scrolling region.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/NewGroup/NewGroupPage.xaml.</remarks>
    public const string ControlGroupsNewScroll = "control_groups_new_scroll";

    /// <summary>Identifies the new group's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/NewGroup/NewGroupPage.xaml.</remarks>
    public const string InputGroupsNewName = "input_groups_new_name";

    /// <summary>Identifies letting only people the user adds join.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/NewGroup/NewGroupPage.xaml.</remarks>
    public const string ButtonGroupsNewMembersonly = "button_groups_new_membersonly";

    /// <summary>Identifies letting anyone with the invite link join.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/NewGroup/NewGroupPage.xaml.</remarks>
    public const string ButtonGroupsNewInvitelink = "button_groups_new_invitelink";

    /// <summary>Namespaces removing chosen people by chat address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/NewGroup/NewGroupPage.xaml.</remarks>
    public const string ButtonGroupsNewRemove = "button_groups_new_remove";

    /// <summary>Identifies how many people can still be added.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/NewGroup/NewGroupPage.xaml.</remarks>
    public const string LabelGroupsNewLimit = "label_groups_new_limit";

    /// <summary>Identifies searching the contacts to add.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/NewGroup/NewGroupPage.xaml.</remarks>
    public const string InputGroupsNewSearch = "input_groups_new_search";

    /// <summary>Identifies the note that there are no contacts to add.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/NewGroup/NewGroupPage.xaml.</remarks>
    public const string LabelGroupsNewEmpty = "label_groups_new_empty";

    /// <summary>Namespaces people who can be added by chat address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/NewGroup/NewGroupPage.xaml.</remarks>
    public const string ItemGroupsNewPerson = "item_groups_new_person";

    /// <summary>Identifies making the group or adding the people chosen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Groups/NewGroup/NewGroupPage.xaml.</remarks>
    public const string ButtonGroupsNewCreate = "button_groups_new_create";

    /// <summary>Identifies the sheet of what can be done with a member.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Groups/GroupMemberPopup.cs.</remarks>
    public const string PopupGroupsMember = "popup_groups_member";

    /// <summary>Identifies messaging a member.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Groups/GroupMemberPopup.cs.</remarks>
    public const string ButtonGroupsMemberMessage = "button_groups_member_message";

    /// <summary>Identifies opening a member's contact card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Groups/GroupMemberPopup.cs.</remarks>
    public const string ButtonGroupsMemberContact = "button_groups_member_contact";

    /// <summary>Identifies making a member an admin.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Groups/GroupMemberPopup.cs.</remarks>
    public const string ButtonGroupsMemberAdmin = "button_groups_member_admin";

    /// <summary>Identifies removing a member from the group.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Groups/GroupMemberPopup.cs.</remarks>
    public const string ButtonGroupsMemberRemove = "button_groups_member_remove";

    /// <summary>Identifies the sheet that edits group texts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Groups/GroupTextEditPopup.cs.</remarks>
    public const string PopupGroupsEdit = "popup_groups_edit";

    /// <summary>Namespaces the fields of the group text sheet by field key.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Groups/GroupTextEditPopup.cs.</remarks>
    public const string InputGroupsEditField = "input_groups_edit_field";

    /// <summary>Identifies saving group texts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Groups/GroupTextEditPopup.cs.</remarks>
    public const string ButtonGroupsEditSave = "button_groups_edit_save";

    /// <summary>Identifies the sheet of groups shared with a contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Groups/SharedGroupsPopup.cs.</remarks>
    public const string PopupGroupsShared = "popup_groups_shared";

    /// <summary>Namespaces shared groups by group address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Groups/SharedGroupsPopup.cs.</remarks>
    public const string ItemGroupsSharedGroup = "item_groups_shared_group";

    /// <summary>Identifies the list of the user's contracts, opened as a page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string ScreenContractsList = "screen_contracts_list";

    /// <summary>Identifies the message after a wrong PIN.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Password/CheckPasswordPopup.cs.</remarks>
    public const string LabelSecurityPasswordError = "label_security_password_error";

    /// <summary>Identifies showing or hiding the PIN.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Password/CheckPasswordPopup.cs.</remarks>
    public const string ButtonSecurityPasswordVisibility = "button_security_password_visibility";

    /// <summary>Identifies using the fingerprint instead of the PIN.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Password/CheckPasswordPopup.cs.</remarks>
    public const string ButtonSecurityPasswordBiometrics = "button_security_password_biometrics";

    /// <summary>Identifies the link to the forgotten PIN page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Password/CheckPasswordPopup.cs.</remarks>
    public const string ButtonSecurityPasswordForgot = "button_security_password_forgot";

    /// <summary>Identifies the forgotten PIN page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Security/ForgotPin/ForgotPinPage.xaml.</remarks>
    public const string ScreenSecurityForgotpin = "screen_security_forgotpin";

    /// <summary>Identifies leaving the forgotten PIN page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Security/ForgotPin/ForgotPinPage.xaml.</remarks>
    public const string ButtonSecurityForgotpinBack = "button_security_forgotpin_back";

    /// <summary>Identifies turning on biometrics or setting a new PIN with them.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Security/ForgotPin/ForgotPinPage.xaml.</remarks>
    public const string ButtonSecurityForgotpinReset = "button_security_forgotpin_reset";

    /// <summary>Identifies the message when the user could not be confirmed.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Security/ForgotPin/ForgotPinPage.xaml.</remarks>
    public const string LabelSecurityForgotpinStatus = "label_security_forgotpin_status";

    /// <summary>Identifies the starting screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Startup/LoadingPage.xaml.</remarks>
    public const string ScreenStartupLoading = "screen_startup_loading";

    /// <summary>Identifies the starting screen's status text.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Startup/LoadingPage.xaml.</remarks>
    public const string LabelStartupLoadingStatus = "label_startup_loading_status";

    /// <summary>Identifies the hint shown when starting takes longer than usual.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Startup/LoadingPage.xaml.</remarks>
    public const string LabelStartupLoadingSlow = "label_startup_loading_slow";

    /// <summary>Identifies the starting screen's animated logo.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Startup/LoadingPage.xaml.</remarks>
    public const string ImageStartupLoadingLogo = "image_startup_loading_logo";

    /// <summary>Identifies the page shown when the app could not start.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/BootstrapErrorPage.xaml.</remarks>
    public const string ScreenStartupError = "screen_startup_error";

    /// <summary>Identifies the startup error title.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/BootstrapErrorPage.xaml.</remarks>
    public const string LabelStartupErrorTitle = "label_startup_error_title";

    /// <summary>Identifies the message when trying again did not start the app.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/BootstrapErrorPage.xaml.</remarks>
    public const string LabelStartupErrorRetryfailed = "label_startup_error_retryfailed";

    /// <summary>Identifies the message that the details were copied.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/BootstrapErrorPage.xaml.</remarks>
    public const string LabelStartupErrorCopied = "label_startup_error_copied";

    /// <summary>Identifies trying to start the app again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/BootstrapErrorPage.xaml.</remarks>
    public const string ButtonStartupErrorRetry = "button_startup_error_retry";

    /// <summary>Identifies copying the error details for support.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/BootstrapErrorPage.xaml.</remarks>
    public const string ButtonStartupErrorCopy = "button_startup_error_copy";

    /// <summary>Identifies the error details.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/BootstrapErrorPage.xaml.</remarks>
    public const string LabelStartupErrorDetails = "label_startup_error_details";

    /// <summary>Identifies the camera state of the scanner.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ControlMainQrscanCamera = "control_main_qrscan_camera";

    /// <summary>Identifies closing the scanner.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ButtonMainQrscanClose = "button_main_qrscan_close";

    /// <summary>Identifies switching to the phone's other camera.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ButtonMainQrscanSwitchcamera = "button_main_qrscan_switchcamera";

    /// <summary>Identifies turning the camera light on or off.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ButtonMainQrscanLight = "button_main_qrscan_light";

    /// <summary>Identifies the scan frame, shown while the camera can look for codes.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ControlMainQrscanFrame = "control_main_qrscan_frame";

    /// <summary>Identifies the check mark after the camera picked up a code that opens.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ImageMainQrscanSuccess = "image_main_qrscan_success";

    /// <summary>Identifies the line that says a scanned code can't be used, isn't valid, is being checked or couldn't be prepared.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string LabelMainQrscanFeedback = "label_main_qrscan_feedback";

    /// <summary>Identifies trying a scanned code again after a temporary failure.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ButtonMainQrscanRetry = "button_main_qrscan_retry";

    /// <summary>Identifies the text that the app may not use the camera.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string LabelMainQrscanPermission = "label_main_qrscan_permission";

    /// <summary>Identifies the text that the camera couldn't start.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string LabelMainQrscanCameraunavailable = "label_main_qrscan_cameraunavailable";

    /// <summary>Identifies opening the phone's settings when the camera can't be used.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ButtonMainQrscanSettings = "button_main_qrscan_settings";

    /// <summary>Identifies starting the camera again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ButtonMainQrscanRetrycamera = "button_main_qrscan_retrycamera";

    /// <summary>Identifies going back from Enter a code to the camera.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ButtonMainQrscanManualback = "button_main_qrscan_manualback";

    /// <summary>Identifies the check mark after a typed code that opens.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ImageMainQrscanManualsuccess = "image_main_qrscan_manualsuccess";

    /// <summary>Identifies the line about a typed code that can't be used, isn't valid or is being checked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string LabelMainQrscanManualfeedback = "label_main_qrscan_manualfeedback";

    /// <summary>Identifies trying a typed code again after a temporary failure.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ButtonMainQrscanManualretry = "button_main_qrscan_manualretry";

    /// <summary>Identifies the Can't open this code sheet after a scan.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Scan/ScanCantOpenPopup.cs.</remarks>
    public const string PopupScanCantopen = "popup_scan_cantopen";

    /// <summary>Identifies the text a code holds, shown only for codes that aren't the app's.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Scan/ScanCantOpenPopup.cs.</remarks>
    public const string LabelScanCantopenText = "label_scan_cantopen_text";

    /// <summary>Identifies scanning again after a code that can't be opened.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Scan/ScanCantOpenPopup.cs.</remarks>
    public const string ButtonScanCantopenAgain = "button_scan_cantopen_again";

    /// <summary>Identifies copying the text a code holds.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Scan/ScanCantOpenPopup.cs.</remarks>
    public const string ButtonScanCantopenCopy = "button_scan_cantopen_copy";

    /// <summary>Identifies the sheet that says a scanned code needs a valid ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Scan/ScanNeedsIdPopup.cs.</remarks>
    public const string PopupScanNeedsid = "popup_scan_needsid";

    /// <summary>Identifies getting, renewing or following the ID from the needs-ID sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Scan/ScanNeedsIdPopup.cs.</remarks>
    public const string ButtonScanNeedsidGetid = "button_scan_needsid_getid";

    /// <summary>Identifies closing the needs-ID sheet and scanning on.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Scan/ScanNeedsIdPopup.cs.</remarks>
    public const string ButtonScanNeedsidNotnow = "button_scan_needsid_notnow";

    /// <summary>Identifies the progress shown while the camera starts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ControlMainQrscanStarting = "control_main_qrscan_starting";

    /// <summary>Identifies the progress shown while a scanned code is checked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/QR/ScanQrCodePage.xaml.</remarks>
    public const string ControlMainQrscanValidating = "control_main_qrscan_validating";

    /// <summary>Identifies the Wallet tab.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ScreenWalletMain = "screen_wallet_main";

    /// <summary>Identifies going back from the wallet when it is opened as a page of its own.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ButtonWalletMainBack = "button_wallet_main_back";

    /// <summary>Identifies opening what the wallet is for.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ButtonWalletMainExplain = "button_wallet_main_explain";

    /// <summary>Identifies the sheet that says what the wallet is for.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletExplainerPopup.cs.</remarks>
    public const string PopupWalletMainExplain = "popup_wallet_main_explain";

    /// <summary>Identifies the wallet's content, which is pulled down to load it again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ControlWalletMainScroll = "control_wallet_main_scroll";

    /// <summary>Identifies the wallet's balance.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string LabelWalletMainBalance = "label_wallet_main_balance";

    /// <summary>Identifies the amount reserved for payments waiting to be picked up.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string LabelWalletMainReserved = "label_wallet_main_reserved";

    /// <summary>Identifies opening Add money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ButtonWalletMainAdd = "button_wallet_main_add";

    /// <summary>Identifies opening Cash out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ButtonWalletMainCashout = "button_wallet_main_cashout";

    /// <summary>Identifies sending money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ButtonWalletMainSend = "button_wallet_main_send";

    /// <summary>Identifies asking someone to pay.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ButtonWalletMainRequest = "button_wallet_main_request";

    /// <summary>Identifies opening all tokens.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ButtonWalletMainAlltokens = "button_wallet_main_alltokens";

    /// <summary>Identifies the message that the tokens couldn't be loaded.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string LabelWalletMainTokenserror = "label_wallet_main_tokenserror";

    /// <summary>Identifies loading the tokens again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ButtonWalletMainTokensretry = "button_wallet_main_tokensretry";

    /// <summary>Identifies the message that the tokens show when online.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string LabelWalletMainTokensoffline = "label_wallet_main_tokensoffline";

    /// <summary>Identifies the message that there are no tokens.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string LabelWalletMainTokensempty = "label_wallet_main_tokensempty";

    /// <summary>Identifies a token in the wallet's Tokens section.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ItemWalletMainToken = "item_wallet_main_token";

    /// <summary>Identifies creating a token.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ButtonWalletMainCreatetoken = "button_wallet_main_createtoken";

    /// <summary>Identifies opening all payments.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ButtonWalletMainAllhistory = "button_wallet_main_allhistory";

    /// <summary>Identifies the message that the payments couldn't be loaded.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string LabelWalletMainHistoryerror = "label_wallet_main_historyerror";

    /// <summary>Identifies loading the payments again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ButtonWalletMainHistoryretry = "button_wallet_main_historyretry";

    /// <summary>Identifies the message that the payments show when online.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string LabelWalletMainHistoryoffline = "label_wallet_main_historyoffline";

    /// <summary>Identifies the message that there are no payments.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string LabelWalletMainHistoryempty = "label_wallet_main_historyempty";

    /// <summary>Identifies a payment in the wallet's History section.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ItemWalletMainPayment = "item_wallet_main_payment";

    /// <summary>Identifies Add money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AddMoney/AddMoneyPage.xaml.</remarks>
    public const string ScreenWalletAdd = "screen_wallet_add";

    /// <summary>Identifies going back from Add money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AddMoney/AddMoneyPage.xaml.</remarks>
    public const string ButtonWalletAddBack = "button_wallet_add_back";

    /// <summary>Identifies the balance on Add money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AddMoney/AddMoneyPage.xaml.</remarks>
    public const string LabelWalletAddBalance = "label_wallet_add_balance";

    /// <summary>Identifies the message that the payment services couldn't be loaded on Add money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AddMoney/AddMoneyPage.xaml.</remarks>
    public const string LabelWalletAddError = "label_wallet_add_error";

    /// <summary>Identifies loading the payment services of Add money again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AddMoney/AddMoneyPage.xaml.</remarks>
    public const string ButtonWalletAddRetry = "button_wallet_add_retry";

    /// <summary>Identifies the message that Add money needs a connection.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AddMoney/AddMoneyPage.xaml.</remarks>
    public const string LabelWalletAddOffline = "label_wallet_add_offline";

    /// <summary>Identifies the message that no payment service can add money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AddMoney/AddMoneyPage.xaml.</remarks>
    public const string LabelWalletAddEmpty = "label_wallet_add_empty";

    /// <summary>Identifies a payment service on Add money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AddMoney/AddMoneyPage.xaml.</remarks>
    public const string ItemWalletAddService = "item_wallet_add_service";

    /// <summary>Identifies asking someone to pay, from Add money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AddMoney/AddMoneyPage.xaml.</remarks>
    public const string ButtonWalletAddAsk = "button_wallet_add_ask";

    /// <summary>Identifies the amount page of Add money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string ScreenWalletAmount = "screen_wallet_amount";

    /// <summary>Identifies going back from the amount page of Add money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string ButtonWalletAmountBack = "button_wallet_amount_back";

    /// <summary>Identifies the payment service on the amount page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string LabelWalletAmountService = "label_wallet_amount_service";

    /// <summary>Identifies picking another payment service.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string ButtonWalletAmountChange = "button_wallet_amount_change";

    /// <summary>Identifies the amount to add.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string InputWalletAmountAmount = "input_wallet_amount_amount";

    /// <summary>Identifies what is wrong with the amount to add.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string LabelWalletAmountProblem = "label_wallet_amount_problem";

    /// <summary>Identifies waiting for the payment service to take the payment.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string LabelWalletAmountWaiting = "label_wallet_amount_waiting";

    /// <summary>Identifies the message that the money was added.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string LabelWalletAmountDone = "label_wallet_amount_done";

    /// <summary>Identifies the message that the payment didn't go through.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string LabelWalletAmountFailed = "label_wallet_amount_failed";

    /// <summary>Identifies trying to add money again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string ButtonWalletAmountRetry = "button_wallet_amount_retry";

    /// <summary>Identifies starting the payment.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string ButtonWalletAmountContinue = "button_wallet_amount_continue";

    /// <summary>Identifies going back to the wallet after adding money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string ButtonWalletAmountDone = "button_wallet_amount_done";

    /// <summary>Identifies Cash out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string ScreenWalletCashout = "screen_wallet_cashout";

    /// <summary>Identifies going back from Cash out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string ButtonWalletCashoutBack = "button_wallet_cashout_back";

    /// <summary>Identifies the message that the payment services couldn't be loaded on Cash out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string LabelWalletCashoutError = "label_wallet_cashout_error";

    /// <summary>Identifies loading the payment services of Cash out again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string ButtonWalletCashoutRetry = "button_wallet_cashout_retry";

    /// <summary>Identifies the message that Cash out needs a connection.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string LabelWalletCashoutOffline = "label_wallet_cashout_offline";

    /// <summary>Identifies the message that no payment service can cash out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string LabelWalletCashoutEmpty = "label_wallet_cashout_empty";

    /// <summary>Identifies the amount that can be cashed out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string LabelWalletCashoutAvailable = "label_wallet_cashout_available";

    /// <summary>Identifies the reserved amount on Cash out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string LabelWalletCashoutReserved = "label_wallet_cashout_reserved";

    /// <summary>Identifies the amount to cash out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string InputWalletCashoutAmount = "input_wallet_cashout_amount";

    /// <summary>Identifies what is wrong with the amount to cash out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string LabelWalletCashoutProblem = "label_wallet_cashout_problem";

    /// <summary>Identifies the payment service that pays out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string LabelWalletCashoutService = "label_wallet_cashout_service";

    /// <summary>Identifies picking another payment service to pay out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string ButtonWalletCashoutChange = "button_wallet_cashout_change";

    /// <summary>Identifies waiting for the payment service to pay out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string LabelWalletCashoutWaiting = "label_wallet_cashout_waiting";

    /// <summary>Identifies the message that the money was paid out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string LabelWalletCashoutDone = "label_wallet_cashout_done";

    /// <summary>Identifies the message that the money couldn't be paid out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string LabelWalletCashoutFailed = "label_wallet_cashout_failed";

    /// <summary>Identifies trying to cash out again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string ButtonWalletCashoutTryagain = "button_wallet_cashout_tryagain";

    /// <summary>Identifies cashing out the amount.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string ButtonWalletCashoutConfirm = "button_wallet_cashout_confirm";

    /// <summary>Identifies going back to the wallet after cashing out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string ButtonWalletCashoutDone = "button_wallet_cashout_done";

    /// <summary>Identifies a payment waiting to be picked up.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PendingPayment/PendingPaymentPage.xaml.</remarks>
    public const string ScreenWalletPending = "screen_wallet_pending";

    /// <summary>Identifies going back from a payment waiting to be picked up.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PendingPayment/PendingPaymentPage.xaml.</remarks>
    public const string ButtonWalletPendingBack = "button_wallet_pending_back";

    /// <summary>Identifies if a payment waits to be picked up or has expired.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PendingPayment/PendingPaymentPage.xaml.</remarks>
    public const string LabelWalletPendingState = "label_wallet_pending_state";

    /// <summary>Identifies the amount of a payment waiting to be picked up.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PendingPayment/PendingPaymentPage.xaml.</remarks>
    public const string LabelWalletPendingAmount = "label_wallet_pending_amount";

    /// <summary>Identifies when a payment waiting to be picked up expires.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PendingPayment/PendingPaymentPage.xaml.</remarks>
    public const string LabelWalletPendingExpires = "label_wallet_pending_expires";

    /// <summary>Identifies showing the code of a payment waiting to be picked up.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PendingPayment/PendingPaymentPage.xaml.</remarks>
    public const string ButtonWalletPendingShowcode = "button_wallet_pending_showcode";

    /// <summary>Identifies sharing the code of a payment waiting to be picked up.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PendingPayment/PendingPaymentPage.xaml.</remarks>
    public const string ButtonWalletPendingShare = "button_wallet_pending_share";

    /// <summary>Identifies the code of a payment waiting to be picked up.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PendingPayment/PendingPaymentPage.xaml.</remarks>
    public const string ImageWalletPendingCode = "image_wallet_pending_code";

    /// <summary>Identifies sending a payment waiting to be picked up again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PendingPayment/PendingPaymentPage.xaml.</remarks>
    public const string ButtonWalletPendingResend = "button_wallet_pending_resend";

    /// <summary>Identifies accepting a payment code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PaymentAcceptance/PaymentAcceptancePage.xaml.</remarks>
    public const string ScreenWalletAccept = "screen_wallet_accept";

    /// <summary>Identifies closing a payment code without answering.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PaymentAcceptance/PaymentAcceptancePage.xaml.</remarks>
    public const string ButtonWalletAcceptClose = "button_wallet_accept_close";

    /// <summary>Identifies who pays with the code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PaymentAcceptance/PaymentAcceptancePage.xaml.</remarks>
    public const string LabelWalletAcceptSender = "label_wallet_accept_sender";

    /// <summary>Identifies the amount of the payment code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PaymentAcceptance/PaymentAcceptancePage.xaml.</remarks>
    public const string LabelWalletAcceptAmount = "label_wallet_accept_amount";

    /// <summary>Identifies the note that the code can be accepted.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PaymentAcceptance/PaymentAcceptancePage.xaml.</remarks>
    public const string LabelWalletAcceptReady = "label_wallet_accept_ready";

    /// <summary>Identifies the message that the code has expired.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PaymentAcceptance/PaymentAcceptancePage.xaml.</remarks>
    public const string LabelWalletAcceptExpired = "label_wallet_accept_expired";

    /// <summary>Identifies the message that accepting needs a connection.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PaymentAcceptance/PaymentAcceptancePage.xaml.</remarks>
    public const string LabelWalletAcceptOffline = "label_wallet_accept_offline";

    /// <summary>Identifies declining a payment code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PaymentAcceptance/PaymentAcceptancePage.xaml.</remarks>
    public const string ButtonWalletAcceptDecline = "button_wallet_accept_decline";

    /// <summary>Identifies accepting a payment code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PaymentAcceptance/PaymentAcceptancePage.xaml.</remarks>
    public const string ButtonWalletAcceptAccept = "button_wallet_accept_accept";

    /// <summary>Identifies a payment that came in or went out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AccoutEvent/AccountEventPage.xaml.</remarks>
    public const string ScreenWalletPayment = "screen_wallet_payment";

    /// <summary>Identifies going back from a payment.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AccoutEvent/AccountEventPage.xaml.</remarks>
    public const string ButtonWalletPaymentBack = "button_wallet_payment_back";

    /// <summary>Identifies the signed amount of a payment.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AccoutEvent/AccountEventPage.xaml.</remarks>
    public const string LabelWalletPaymentAmount = "label_wallet_payment_amount";

    /// <summary>Identifies who a payment was from or to.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AccoutEvent/AccountEventPage.xaml.</remarks>
    public const string LabelWalletPaymentParty = "label_wallet_payment_party";

    /// <summary>Identifies the shortened transaction number.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AccoutEvent/AccountEventPage.xaml.</remarks>
    public const string LabelWalletPaymentTransaction = "label_wallet_payment_transaction";

    /// <summary>Identifies copying the transaction number.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AccoutEvent/AccountEventPage.xaml.</remarks>
    public const string ButtonWalletPaymentCopy = "button_wallet_payment_copy";

    /// <summary>Identifies opening the link in a payment's message.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AccoutEvent/AccountEventPage.xaml.</remarks>
    public const string ButtonWalletPaymentLink = "button_wallet_payment_link";

    /// <summary>Identifies opening the chat with the other party of a payment.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AccoutEvent/AccountEventPage.xaml.</remarks>
    public const string ButtonWalletPaymentChat = "button_wallet_payment_chat";

    /// <summary>Identifies the receipt of a payment the user made.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PaymentReceipt/PaymentReceiptPage.xaml.</remarks>
    public const string ScreenWalletReceipt = "screen_wallet_receipt";

    /// <summary>Identifies the amount and who was paid.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PaymentReceipt/PaymentReceiptPage.xaml.</remarks>
    public const string LabelWalletReceiptSummary = "label_wallet_receipt_summary";

    /// <summary>Identifies the amount on the receipt.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PaymentReceipt/PaymentReceiptPage.xaml.</remarks>
    public const string LabelWalletReceiptAmount = "label_wallet_receipt_amount";

    /// <summary>Identifies closing the receipt.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PaymentReceipt/PaymentReceiptPage.xaml.</remarks>
    public const string ButtonWalletReceiptDone = "button_wallet_receipt_done";

    /// <summary>Identifies the balance loading.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ControlWalletMainBalanceloading = "control_wallet_main_balanceloading";

    /// <summary>Identifies the message that the balance shows when online.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string LabelWalletMainBalanceoffline = "label_wallet_main_balanceoffline";

    /// <summary>Identifies the message that the balance couldn't be loaded.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string LabelWalletMainBalanceerror = "label_wallet_main_balanceerror";

    /// <summary>Identifies loading the balance again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ButtonWalletMainBalanceretry = "button_wallet_main_balanceretry";

    /// <summary>Identifies the total of the payment codes waiting to be picked up.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string LabelWalletMainWaiting = "label_wallet_main_waiting";

    /// <summary>Identifies the tokens loading.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ControlWalletMainTokensloading = "control_wallet_main_tokensloading";

    /// <summary>Identifies the payments loading.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string ControlWalletMainHistoryloading = "control_wallet_main_historyloading";

    /// <summary>Identifies the payment services loading on Add money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AddMoney/AddMoneyPage.xaml.</remarks>
    public const string ControlWalletAddLoading = "control_wallet_add_loading";

    /// <summary>Identifies the message that payment services need an approved ID, on Add money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AddMoney/AddMoneyPage.xaml.</remarks>
    public const string LabelWalletAddNeedsid = "label_wallet_add_needsid";

    /// <summary>Identifies getting an ID, from Add money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AddMoney/AddMoneyPage.xaml.</remarks>
    public const string ButtonWalletAddGetid = "button_wallet_add_getid";

    /// <summary>Identifies the message that payment services need an approved ID, on the amount page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string LabelWalletAmountNeedsid = "label_wallet_amount_needsid";

    /// <summary>Identifies getting an ID, from the amount page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string ButtonWalletAmountGetid = "button_wallet_amount_getid";

    /// <summary>Identifies the message that adding money needs a connection.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string LabelWalletAmountOffline = "label_wallet_amount_offline";

    /// <summary>Identifies the payment services loading on Cash out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string ControlWalletCashoutLoading = "control_wallet_cashout_loading";

    /// <summary>Identifies the message that payment services need an approved ID, on Cash out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string LabelWalletCashoutNeedsid = "label_wallet_cashout_needsid";

    /// <summary>Identifies getting an ID, from Cash out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string ButtonWalletCashoutGetid = "button_wallet_cashout_getid";

    /// <summary>Identifies the total of the payment codes waiting to be picked up, on Cash out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string LabelWalletCashoutPending = "label_wallet_cashout_pending";

    /// <summary>Identifies what happens to the money of a payment code that waits.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PendingPayment/PendingPaymentPage.xaml.</remarks>
    public const string LabelWalletPendingInfo = "label_wallet_pending_info";

    /// <summary>Identifies the message that a payment code expired before it was picked up.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PendingPayment/PendingPaymentPage.xaml.</remarks>
    public const string LabelWalletPendingExpired = "label_wallet_pending_expired";

    /// <summary>Identifies the message that sending a payment code again needs a connection.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/PendingPayment/PendingPaymentPage.xaml.</remarks>
    public const string LabelWalletPendingOffline = "label_wallet_pending_offline";

    /// <summary>Identifies the scrolling content of Home.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ControlMainHomeScroll = "control_main_home_scroll";

    /// <summary>Identifies the indicator Home shows while it reads the ID card and the requests the first time.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ControlMainHomeLoading = "control_main_home_loading";

    /// <summary>Identifies the ID card on Home, keyed by its state.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ControlMainHomeIdcard = "control_main_home_idcard";

    /// <summary>Identifies a request under Needs you on Home, keyed by its notification.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ItemMainHomeNeedsyou = "item_main_home_needsyou";

    /// <summary>Identifies See all next to Needs you on Home, which opens Notifications.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ButtonMainHomeNeedsyouall = "button_main_home_needsyouall";

    /// <summary>Identifies the Send money shortcut on Home.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ButtonMainHomeSendmoney = "button_main_home_sendmoney";

    /// <summary>Identifies the Request money shortcut on Home.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ButtonMainHomeRequestmoney = "button_main_home_requestmoney";

    /// <summary>Identifies the New contract shortcut on Home.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ButtonMainHomeNewcontract = "button_main_home_newcontract";

    /// <summary>Identifies the Add a contact shortcut on Home.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ButtonMainHomeAddcontact = "button_main_home_addcontact";

    /// <summary>Identifies the notice on Home, shown while offline, that sending and requesting money need a connection.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ControlMainHomeOffline = "control_main_home_offline";

    /// <summary>Identifies the Tokens row under More in the app on Home.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ButtonMainHomeTokens = "button_main_home_tokens";

    /// <summary>Identifies the Smart things row under More in the app on Home.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ButtonMainHomeThings = "button_main_home_things";

    /// <summary>Identifies the Settings row that opens the user's ID applications.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsIdapplications = "button_main_settings_idapplications";

    /// <summary>Identifies the Settings row, under Beta, that opens the NFC tester.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsNfctester = "button_main_settings_nfctester";

    /// <summary>Identifies the notice on Home that the ID card or the requests could not be read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ControlMainHomeError = "control_main_home_error";

    /// <summary>Identifies Try again on Home's error notice, which reads the ID card and the requests again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ButtonMainHomeRetry = "button_main_home_retry";

    /// <summary>Identifies the chip on Home's ID card that says the card's state in words.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string LabelMainHomeIdcardStatus = "label_main_home_idcardstatus";

    /// <summary>Identifies the title of Home's ID card when it does not show the person.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string LabelMainHomeIdcardTitle = "label_main_home_idcardtitle";

    /// <summary>Identifies the text on Home's ID card that says what the state means and what happens next.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string LabelMainHomeIdcardBody = "label_main_home_idcardbody";

    /// <summary>Identifies how long a verified ID is valid, on Home's ID card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string LabelMainHomeIdcardValiduntil = "label_main_home_idcardvaliduntil";

    /// <summary>Identifies the spinner that holds the place of the provider's banner on Home until branding has loaded.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ControlMainHomeBannerloading = "control_main_home_bannerloading";

    /// <summary>Identifies the note on the PIN sheet that says why the PIN is asked for instead of the fingerprint or face.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Password/CheckPasswordPopup.cs.</remarks>
    public const string LabelSecurityPasswordNotice = "label_security_password_notice";

    /// <summary>Identifies the message that the phone's fingerprints or faces have changed, so they cannot set a new PIN.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Security/ForgotPin/ForgotPinPage.xaml.</remarks>
    public const string LabelSecurityForgotpinChanged = "label_security_forgotpin_changed";

    /// <summary>Identifies going back from the list of contracts opened as a page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string ButtonContractsListBack = "button_contracts_list_back";

    /// <summary>Identifies the question mark that explains contracts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string ButtonContractsListExplain = "button_contracts_list_explain";

    /// <summary>Identifies New on the list of contracts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string ButtonContractsListNew = "button_contracts_list_new";

    /// <summary>Identifies the search field of the list of contracts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string InputContractsListSearch = "input_contracts_list_search";

    /// <summary>Identifies the scrolling list of contracts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string ControlContractsListScroll = "control_contracts_list_scroll";

    /// <summary>Identifies the contracts loading.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string ControlContractsListLoading = "control_contracts_list_loading";

    /// <summary>Identifies the message that there are no contracts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string LabelContractsListEmpty = "label_contracts_list_empty";

    /// <summary>Identifies starting a contract from the empty list.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string ButtonContractsListEmptyNew = "button_contracts_list_empty_new";

    /// <summary>Identifies the message that a search found no contracts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string LabelContractsListNomatches = "label_contracts_list_nomatches";

    /// <summary>Identifies the message that the contracts show when online.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string LabelContractsListOffline = "label_contracts_list_offline";

    /// <summary>Identifies trying again while offline.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string ButtonContractsListOfflineRetry = "button_contracts_list_offline_retry";

    /// <summary>Identifies the message that the contracts couldn't be loaded.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string LabelContractsListError = "label_contracts_list_error";

    /// <summary>Identifies loading the contracts again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string ButtonContractsListRetry = "button_contracts_list_retry";

    /// <summary>Identifies opening or closing the ended and declined contracts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string ButtonContractsListEnded = "button_contracts_list_ended";

    /// <summary>Identifies the sheet that explains contracts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/ContractsExplainerPopup.cs.</remarks>
    public const string PopupContractsListExplain = "popup_contracts_list_explain";

    /// <summary>Identifies a contract in the list.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string ItemContractsListContract = "item_contracts_list_contract";

    /// <summary>Identifies a request to see a contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string ItemContractsListRequest = "item_contracts_list_request";

    /// <summary>Identifies contracts with the same name folded into one row.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string ItemContractsListFamily = "item_contracts_list_family";

    /// <summary>Identifies a group heading.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string LabelContractsListGroup = "label_contracts_list_group";

    /// <summary>Identifies a group's count.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string LabelContractsListCount = "label_contracts_list_count";

    /// <summary>Identifies loading more contracts in a group.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/MyContracts/MyContractsPage.xaml.</remarks>
    public const string ButtonContractsListMore = "button_contracts_list_more";

    /// <summary>Identifies the Needs you section on Home, which is hidden while nothing needs the user.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ControlMainHomeNeedsyou = "control_main_home_needsyou";

    /// <summary>Identifies what the tokens are worth, per currency.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/MyWallet/WalletPage.xaml.</remarks>
    public const string LabelWalletMainTokensworth = "label_wallet_main_tokensworth";

    /// <summary>Identifies opening the calculator for the amount to add.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string ButtonWalletAmountCalculator = "button_wallet_amount_calculator";

    /// <summary>Identifies opening the calculator for the amount to cash out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string ButtonWalletCashoutCalculator = "button_wallet_cashout_calculator";

    /// <summary>Identifies what is wrong with the amount to send.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SendPayment/SendPaymentPage.xaml.</remarks>
    public const string LabelWalletSendAmountproblem = "label_wallet_send_amountproblem";

    /// <summary>Identifies what is wrong with the extra amount to send.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SendPayment/SendPaymentPage.xaml.</remarks>
    public const string LabelWalletSendExtraproblem = "label_wallet_send_extraproblem";

    /// <summary>Identifies what is wrong with the amount to pay.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/Payment/PaymentPage.xaml.</remarks>
    public const string LabelWalletPayAmountproblem = "label_wallet_pay_amountproblem";

    /// <summary>Identifies what is wrong with the extra amount to pay.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/Payment/PaymentPage.xaml.</remarks>
    public const string LabelWalletPayExtraproblem = "label_wallet_pay_extraproblem";

    /// <summary>Identifies what is wrong with the amount to request.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/RequestPayment/RequestPaymentPage.xaml.</remarks>
    public const string LabelWalletRequestAmountproblem = "label_wallet_request_amountproblem";

    /// <summary>Identifies what is wrong with the extra amount to request.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/RequestPayment/RequestPaymentPage.xaml.</remarks>
    public const string LabelWalletRequestExtraproblem = "label_wallet_request_extraproblem";

    /// <summary>Identifies the line on the PIN sheet that says what the user confirms.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Password/CheckPasswordPopup.cs.</remarks>
    public const string LabelSecurityPasswordDetails = "label_security_password_details";

    /// <summary>Identifies Back on Profile.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsBack = "button_main_settings_back";

    /// <summary>Identifies the notice on Profile that changing the PIN and the actions on the ID need a connection.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ControlMainSettingsOffline = "control_main_settings_offline";

    /// <summary>Identifies the notice on Profile that the ID could not be read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ControlMainSettingsError = "control_main_settings_error";

    /// <summary>Identifies Try again on the notice on Profile that the ID could not be read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsRetry = "button_main_settings_retry";

    /// <summary>Identifies the spinner on Profile while the ID is read the first time.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ControlMainSettingsLoading = "control_main_settings_loading";

    /// <summary>Identifies the summary of the user's ID on Profile, keyed by the ID card's state.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ControlMainSettingsIdcard = "control_main_settings_idcard";

    /// <summary>Identifies the user's name in the summary of the ID on Profile.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string LabelMainSettingsIdcardName = "label_main_settings_idcard_name";

    /// <summary>Identifies the chip with the state of the ID in the summary on Profile.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string LabelMainSettingsIdcardStatus = "label_main_settings_idcard_status";

    /// <summary>Identifies how long the ID is valid, in the summary on Profile.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string LabelMainSettingsIdcardValiduntil = "label_main_settings_idcard_validuntil";

    /// <summary>Identifies Show my ID in the summary on Profile.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsShowid = "button_main_settings_showid";

    /// <summary>Identifies Share, which shows the code of the user's ID, in the summary on Profile.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsShareid = "button_main_settings_shareid";

    /// <summary>Identifies the Personal details row on Profile.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsPersonaldetails = "button_main_settings_personaldetails";

    /// <summary>Identifies the Appearance row on Profile.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsAppearance = "button_main_settings_appearance";

    /// <summary>Identifies the switch on Profile that unlocks the app with the fingerprint or face first, with the PIN as backup.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string InputMainSettingsBiometrics = "input_main_settings_biometrics";

    /// <summary>Identifies the switch on Profile that blocks screenshots and screen recording.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string InputMainSettingsScreencapture = "input_main_settings_screencapture";

    /// <summary>Identifies the Your ID on this phone section on Profile, hidden while the app has no ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ControlMainSettingsIdonphone = "control_main_settings_idonphone";

    /// <summary>Identifies the Move to a new phone row on Profile.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsTransferidentity = "button_main_settings_transferidentity";

    /// <summary>Identifies the Report ID as misused row on Profile.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsReportmisused = "button_main_settings_reportmisused";

    /// <summary>Identifies the Try new features switch on Profile.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string InputMainSettingsTryfeatures = "input_main_settings_tryfeatures";

    /// <summary>Identifies the Free up space row on Profile.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsFreespace = "button_main_settings_freespace";

    /// <summary>Identifies the About the app row on Profile.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsAbout = "button_main_settings_about";

    /// <summary>Identifies the sheet where the user picks how the app looks.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/AppearanceSheet.cs.</remarks>
    public const string PopupMainSettingsAppearance = "popup_main_settings_appearance";

    /// <summary>Identifies the choice to look the same as the phone, on the appearance sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/AppearanceSheet.cs.</remarks>
    public const string ButtonMainSettingsThemephone = "button_main_settings_themephone";

    /// <summary>Identifies the light choice on the appearance sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/AppearanceSheet.cs.</remarks>
    public const string ButtonMainSettingsThemelight = "button_main_settings_themelight";

    /// <summary>Identifies the dark choice on the appearance sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/AppearanceSheet.cs.</remarks>
    public const string ButtonMainSettingsThemedark = "button_main_settings_themedark";

    /// <summary>Identifies the sheet with the app's version and build, and the phone it runs on.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/AboutSheet.cs.</remarks>
    public const string PopupMainSettingsAbout = "popup_main_settings_about";

    /// <summary>Identifies the Free up space page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpacePage.xaml.</remarks>
    public const string ScreenMainFreespace = "screen_main_freespace";

    /// <summary>Identifies Back on Free up space.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpacePage.xaml.</remarks>
    public const string ButtonMainFreespaceBack = "button_main_freespace_back";

    /// <summary>Identifies the spinner on Free up space while it reads what is saved.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpacePage.xaml.</remarks>
    public const string ControlMainFreespaceLoading = "control_main_freespace_loading";

    /// <summary>Identifies the notice on Free up space that what is saved could not be read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpacePage.xaml.</remarks>
    public const string ControlMainFreespaceError = "control_main_freespace_error";

    /// <summary>Identifies Try again on the notice on Free up space.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpacePage.xaml.</remarks>
    public const string ButtonMainFreespaceRetry = "button_main_freespace_retry";

    /// <summary>Identifies the card with the saved pictures and attachments on Free up space.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpacePage.xaml.</remarks>
    public const string ControlMainFreespaceSaved = "control_main_freespace_saved";

    /// <summary>Identifies how much the saved pictures and attachments take, on Free up space.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpacePage.xaml.</remarks>
    public const string LabelMainFreespaceSize = "label_main_freespace_size";

    /// <summary>Identifies the button that removes the saved pictures and attachments, hidden when nothing is saved.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpacePage.xaml.</remarks>
    public const string ButtonMainFreespaceFreeup = "button_main_freespace_freeup";

    /// <summary>Identifies the notice on Free up space while the saved pictures and attachments are removed.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpacePage.xaml.</remarks>
    public const string ControlMainFreespaceWorking = "control_main_freespace_working";

    /// <summary>Identifies the card with the user's unfinished ID application on Free up space, hidden when there is none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpacePage.xaml.</remarks>
    public const string ControlMainFreespaceApplication = "control_main_freespace_application";

    /// <summary>Identifies how far the unfinished ID application got, and when it was saved, on Free up space.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpacePage.xaml.</remarks>
    public const string LabelMainFreespaceApplication = "label_main_freespace_application";

    /// <summary>Identifies Continue on the unfinished ID application on Free up space.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpacePage.xaml.</remarks>
    public const string ButtonMainFreespaceContinue = "button_main_freespace_continue";

    /// <summary>Identifies Delete on the unfinished ID application on Free up space.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpacePage.xaml.</remarks>
    public const string ButtonMainFreespaceDelete = "button_main_freespace_delete";

    /// <summary>Identifies going back from Notifications.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ButtonMainNotificationsBack = "button_main_notifications_back";

    /// <summary>Identifies the button that shows or hides the search field on Notifications.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ButtonMainNotificationsSearch = "button_main_notifications_search";

    /// <summary>Identifies the search field on Notifications.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string InputMainNotificationsSearch = "input_main_notifications_search";

    /// <summary>Identifies the indicator shown while Notifications loads for the first time.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ControlMainNotificationsLoading = "control_main_notifications_loading";

    /// <summary>Identifies the notice that the notifications could not be loaded.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string LabelMainNotificationsError = "label_main_notifications_error";

    /// <summary>Identifies Try again on the notice that the notifications could not be loaded.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ButtonMainNotificationsRetry = "button_main_notifications_retry";

    /// <summary>Identifies the line that says there are no notifications.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string LabelMainNotificationsEmpty = "label_main_notifications_empty";

    /// <summary>Identifies the line that says no notification matches the search.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string LabelMainNotificationsNomatch = "label_main_notifications_nomatch";

    /// <summary>Identifies Needs you on Notifications, hidden while no request waits.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ControlMainNotificationsNeedsyou = "control_main_notifications_needsyou";

    /// <summary>Identifies Today on Notifications, hidden while nothing came today.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ControlMainNotificationsToday = "control_main_notifications_today";

    /// <summary>Identifies Earlier on Notifications, hidden while nothing came before today.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ControlMainNotificationsEarlier = "control_main_notifications_earlier";

    /// <summary>Identifies a request under Needs you on Notifications, keyed by its notification.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ItemMainNotificationsRequest = "item_main_notifications_request";

    /// <summary>Identifies a notification under Today or Earlier, keyed by its notification.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ItemMainNotificationsNotice = "item_main_notifications_notice";

    /// <summary>Identifies Show more on Notifications.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ButtonMainNotificationsMore = "button_main_notifications_more";

    /// <summary>Identifies Clear all at the top of Notifications, which removes every notification that needs no answer, with Undo.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ButtonMainNotificationsClear = "button_main_notifications_clear";

    /// <summary>Identifies the heading of a request to see the user's ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionIdentity/PetitionIdentityPage.xaml.</remarks>
    public const string LabelPetitionsIdentityTitle = "label_petitions_identity_title";

    /// <summary>Identifies the warning that the one who asks to see the ID is not a contact.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionIdentity/PetitionIdentityPage.xaml.</remarks>
    public const string LabelPetitionsIdentityNotincontacts = "label_petitions_identity_notincontacts";

    /// <summary>Identifies why the one who asks to see the ID says they ask.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionIdentity/PetitionIdentityPage.xaml.</remarks>
    public const string LabelPetitionsIdentityPurpose = "label_petitions_identity_purpose";

    /// <summary>Identifies "See what you share", which opens the list of what sharing the ID gives.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionIdentity/PetitionIdentityPage.xaml.</remarks>
    public const string ButtonPetitionsIdentityShared = "button_petitions_identity_shared";

    /// <summary>Identifies opening the ID of the one who asks to see the user's ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionIdentity/PetitionIdentityPage.xaml.</remarks>
    public const string ButtonPetitionsIdentitySeeid = "button_petitions_identity_seeid";

    /// <summary>Identifies removing the one who asks to see the ID from the contacts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionIdentity/PetitionIdentityPage.xaml.</remarks>
    public const string ButtonPetitionsIdentityRemovecontact = "button_petitions_identity_removecontact";

    /// <summary>Identifies saying no to a request to see the user's ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionIdentity/PetitionIdentityPage.xaml.</remarks>
    public const string ButtonPetitionsIdentityDecline = "button_petitions_identity_decline";

    /// <summary>Identifies the page where the user confirms someone's details for their ID application.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string ScreenPetitionsPeerreview = "screen_petitions_peerreview";

    /// <summary>Identifies closing the confirmation of someone's details, to finish later.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string ButtonPetitionsPeerreviewClose = "button_petitions_peerreview_close";

    /// <summary>Identifies how many of someone's details the user has checked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string LabelPetitionsPeerreviewProgress = "label_petitions_peerreview_progress";

    /// <summary>Identifies the heading of the confirmation of someone's details.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string LabelPetitionsPeerreviewTitle = "label_petitions_peerreview_title";

    /// <summary>Identifies the card with the detail asked about now.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string ControlPetitionsPeerreviewQuestion = "control_petitions_peerreview_question";

    /// <summary>Identifies the photo asked about when confirming someone's details.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string ImagePetitionsPeerreviewPhoto = "image_petitions_peerreview_photo";

    /// <summary>Identifies the detail asked about now, as the application states it.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string LabelPetitionsPeerreviewValue = "label_petitions_peerreview_value";

    /// <summary>Identifies confirming the detail asked about now.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string ButtonPetitionsPeerreviewYes = "button_petitions_peerreview_yes";

    /// <summary>Identifies saying no because a detail is wrong or unsure.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string ButtonPetitionsPeerreviewNo = "button_petitions_peerreview_no";

    /// <summary>Identifies the acknowledgements and the signature, shown once every detail is confirmed.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string ControlPetitionsPeerreviewConsent = "control_petitions_peerreview_consent";

    /// <summary>Identifies acknowledging responsibility for the confirmation.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string InputPetitionsPeerreviewResponsibility = "input_petitions_peerreview_responsibility";

    /// <summary>Identifies consenting to be linked to the reviewed ID as its reviewer.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string InputPetitionsPeerreviewConsent = "input_petitions_peerreview_consent";

    /// <summary>Identifies confirming that the details are correct.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string InputPetitionsPeerreviewCorrect = "input_petitions_peerreview_correct";

    /// <summary>Identifies signing the confirmation of someone's details.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string ButtonPetitionsPeerreviewSign = "button_petitions_peerreview_sign";

    /// <summary>Identifies the card shown once the confirmation is signed and sent.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string ControlPetitionsPeerreviewDone = "control_petitions_peerreview_done";

    /// <summary>Identifies closing the page once the confirmation is sent.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string ButtonPetitionsPeerreviewDone = "button_petitions_peerreview_done";

    /// <summary>Identifies the checklist of details and the signature.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string ControlPetitionsPeerreviewChecklist = "control_petitions_peerreview_checklist";

    /// <summary>Identifies the note that all details are signed at once.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string LabelPetitionsPeerreviewInfo = "label_petitions_peerreview_info";

    /// <summary>Identifies saying no because the user does not know the one who applies.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string ButtonPetitionsPeerreviewDontknow = "button_petitions_peerreview_dontknow";

    /// <summary>Identifies going back from a signature request.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionSignature/PetitionSignaturePage.xaml.</remarks>
    public const string ButtonPetitionsSignatureBack = "button_petitions_signature_back";

    /// <summary>Identifies the state of the ID of the one who asks for a signature.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionSignature/PetitionSignaturePage.xaml.</remarks>
    public const string LabelPetitionsSignatureState = "label_petitions_signature_state";

    /// <summary>Identifies the list of what signing gives.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionSignature/PetitionSignaturePage.xaml.</remarks>
    public const string ControlPetitionsSignatureShared = "control_petitions_signature_shared";

    /// <summary>Identifies opening the ID of the one who asks: See their ID first, or See who is asking for a website's ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionSignature/PetitionSignaturePage.xaml.</remarks>
    public const string ButtonPetitionsSignatureSeeid = "button_petitions_signature_seeid";

    /// <summary>Identifies saying no to a signature request.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionSignature/PetitionSignaturePage.xaml.</remarks>
    public const string ButtonPetitionsSignatureDecline = "button_petitions_signature_decline";

    /// <summary>Identifies the page that waits for a website's sign-in request after its code is scanned.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Signatures/SignIn/SignInPage.xaml.</remarks>
    public const string ScreenSignaturesSignin = "screen_signatures_signin";

    /// <summary>Identifies cancelling a website sign-in from the header.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Signatures/SignIn/SignInPage.xaml.</remarks>
    public const string ButtonSignaturesSigninClose = "button_signatures_signin_close";

    /// <summary>Identifies the heading that names the website the page waits for.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Signatures/SignIn/SignInPage.xaml.</remarks>
    public const string LabelSignaturesSigninTitle = "label_signatures_signin_title";

    /// <summary>Identifies the notice that the sign-in code could not be read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Signatures/SignIn/SignInPage.xaml.</remarks>
    public const string LabelSignaturesSigninInvalid = "label_signatures_signin_invalid";

    /// <summary>Identifies the notice that an approved ID is needed to sign in.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Signatures/SignIn/SignInPage.xaml.</remarks>
    public const string LabelSignaturesSigninNoid = "label_signatures_signin_noid";

    /// <summary>Identifies the notice that the website could not be reached.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Signatures/SignIn/SignInPage.xaml.</remarks>
    public const string LabelSignaturesSigninError = "label_signatures_signin_error";

    /// <summary>Identifies cancelling the wait, or closing the page once it no longer waits.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Signatures/SignIn/SignInPage.xaml.</remarks>
    public const string ButtonSignaturesSigninCancel = "button_signatures_signin_cancel";

    /// <summary>Identifies the line on Free up space that there is nothing to free up, shown when nothing can be removed and there is no unfinished ID application.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/FreeSpace/FreeSpacePage.xaml.</remarks>
    public const string LabelMainFreespaceNothing = "label_main_freespace_nothing";

    /// <summary>Identifies the notice on a request to confirm someone's details that the app can't show in full, which can only be answered with no.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string LabelPetitionsPeerreviewCannotconfirm = "label_petitions_peerreview_cannotconfirm";

    /// <summary>Identifies saying no to a request to confirm someone's details that the app can't show in full.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string ButtonPetitionsPeerreviewSayno = "button_petitions_peerreview_sayno";

    /// <summary>Identifies the other details an application holds, such as the phone number and email address, shown before the signature.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string LabelPetitionsPeerreviewAlso = "label_petitions_peerreview_also";

    /// <summary>Identifies the text shown while the photo of the one who applies loads.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionPeerReview/PetitionPeerReviewPage.xaml.</remarks>
    public const string LabelPetitionsPeerreviewPhotoloading = "label_petitions_peerreview_photoloading";

    /// <summary>Identifies the application form while it loads.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ControlKycProcessLoading = "control_kyc_process_loading";

    /// <summary>Identifies saying that the application could not be opened; absent while it opens and once it has.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ControlKycProcessOpenfailed = "control_kyc_process_openfailed";

    /// <summary>Identifies trying again to open the application, after opening it failed.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ButtonKycProcessRetryopen = "button_kyc_process_retryopen";

    /// <summary>Identifies the card of details read from the document chip on a form page; absent when the page has none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ControlKycProcessVerified = "control_kyc_process_verified";

    /// <summary>Identifies the action of a form page, such as reading the document chip.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ButtonKycProcessAction = "button_kyc_process_action";

    /// <summary>Identifies what the reviewer asked to change, on the summary; absent when nothing needs changes.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ControlKycProcessIssues = "control_kyc_process_issues";

    /// <summary>Namespaces a detail or photo the reviewer asked to change by its summary mapping; tapping it opens the field.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ItemKycProcessIssue = "item_kyc_process_issue";

    /// <summary>Identifies the reviewer's message, shown on its own when the review names no detail.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string LabelKycProcessMessage = "label_kyc_process_message";

    /// <summary>Identifies the Your ID shows card on the summary, which names what the finished ID shows and what is left off; absent when the template has no optional details.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ControlKycProcessShows = "control_kyc_process_shows";

    /// <summary>Namespaces the switch that keeps an optional detail on the finished ID by its keep group: BDATE or the property key.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string InputKycProcessKeep = "input_kyc_process_keep";

    /// <summary>Identifies the step where the user chooses what the finished ID shows, before Check and send.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ControlKycProcessIdcontents = "control_kyc_process_idcontents";

    /// <summary>Identifies the Always on your ID row, which shows or hides the details every ID holds, in the step where the user chooses what the ID shows.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ButtonKycProcessAlways = "button_kyc_process_always";

    /// <summary>Identifies the details every ID holds, shown when the Always on your ID row is unfolded.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string LabelKycProcessAlwayslist = "label_kyc_process_alwayslist";

    /// <summary>Identifies the line of the Your ID shows card that names what the finished ID shows.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string LabelKycProcessShowssummary = "label_kyc_process_showssummary";

    /// <summary>Identifies going back from the summary to the step where the user chooses what the ID shows.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ButtonKycProcessShowschange = "button_kyc_process_showschange";

    /// <summary>Identifies the footer while the application is being sent.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ControlKycProcessSending = "control_kyc_process_sending";

    /// <summary>Identifies the application status page while the status is read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusLoading = "control_kyc_status_loading";

    /// <summary>Namespaces the status heading by the state key from KycStatusRules.KeyOf.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusState = "control_kyc_status_state";

    /// <summary>Identifies the reviewer's message, shown on its own when the review names no detail.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string LabelKycStatusMessage = "label_kyc_status_message";

    /// <summary>Identifies the list of details and photos to change; absent when the review names none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusIssues = "control_kyc_status_issues";

    /// <summary>Namespaces opening the form at a detail or photo to change by its summary mapping.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusFix = "button_kyc_status_fix";

    /// <summary>Identifies the sent, being checked and ready timeline; absent when the state has none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusTimeline = "control_kyc_status_timeline";

    /// <summary>Identifies the quiet link that withdraws an application that waits for a decision, outside review, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusWithdraw = "button_kyc_status_withdraw";

    /// <summary>Identifies the page that scans the document and reads its chip.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycTravelDocumentPage.xaml.</remarks>
    public const string ScreenKycTravel = "screen_kyc_travel";

    /// <summary>Identifies closing the chip reading page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycTravelDocumentPage.xaml.</remarks>
    public const string ButtonKycTravelClose = "button_kyc_travel_close";

    /// <summary>Identifies starting to scan the document from the introduction.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycTravelDocumentPage.xaml.</remarks>
    public const string ButtonKycTravelScan = "button_kyc_travel_scan";

    /// <summary>Identifies going on with the form without the chip, from the introduction.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycTravelDocumentPage.xaml.</remarks>
    public const string ButtonKycTravelUnsure = "button_kyc_travel_unsure";

    /// <summary>Identifies opening the camera to scan the machine-readable lines.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycTravelDocumentPage.xaml.</remarks>
    public const string ButtonKycTravelStartscan = "button_kyc_travel_startscan";

    /// <summary>Identifies going on to the form after the chip was read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycTravelDocumentPage.xaml.</remarks>
    public const string ButtonKycTravelContinue = "button_kyc_travel_continue";

    /// <summary>Identifies starting the chip read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycTravelDocumentPage.xaml.</remarks>
    public const string ButtonKycTravelReadchip = "button_kyc_travel_readchip";

    /// <summary>Identifies the first recovery action after a failed read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycTravelDocumentPage.xaml.</remarks>
    public const string ButtonKycTravelRetry = "button_kyc_travel_retry";

    /// <summary>Identifies the second recovery action after a failed read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycTravelDocumentPage.xaml.</remarks>
    public const string ButtonKycTravelRecover = "button_kyc_travel_recover";

    /// <summary>Identifies scanning the document details again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycTravelDocumentPage.xaml.</remarks>
    public const string ButtonKycTravelRescan = "button_kyc_travel_rescan";

    /// <summary>Identifies typing the details in the form instead of reading the chip.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycTravelDocumentPage.xaml.</remarks>
    public const string ButtonKycTravelManual = "button_kyc_travel_manual";

    /// <summary>Identifies My things: the requests that need the user, their own things and the things shared with them.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string ScreenThingsList = "screen_things_list";

    /// <summary>Identifies going back from My things.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string ButtonThingsListBack = "button_things_list_back";

    /// <summary>Identifies the question mark that explains smart things.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string ButtonThingsListExplain = "button_things_list_explain";

    /// <summary>Identifies adding a thing by scanning its code, in My things.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string ButtonThingsListAdd = "button_things_list_add";

    /// <summary>Identifies the chip that says Smart things is a preview.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string LabelThingsListPreview = "label_things_list_preview";

    /// <summary>Identifies the spinner while My things loads.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string ControlThingsListLoading = "control_things_list_loading";

    /// <summary>Identifies Needs you in My things, which is hidden while no request waits.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string ControlThingsListNeedsyou = "control_things_list_needsyou";

    /// <summary>Identifies a request under Needs you in My things, keyed by its notification.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string ItemThingsListRequest = "item_things_list_request";

    /// <summary>Identifies the user's own things in My things, hidden while there are none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string ControlThingsListYours = "control_things_list_yours";

    /// <summary>Identifies the things shared with the user in My things, hidden while there are none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string ControlThingsListShared = "control_things_list_shared";

    /// <summary>Identifies a thing in My things, keyed by the stored thing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string ItemThingsListThing = "item_things_list_thing";

    /// <summary>Identifies the empty My things, shown when there are no things and no requests.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string ControlThingsListEmpty = "control_things_list_empty";

    /// <summary>Identifies adding a thing from the empty My things.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string ButtonThingsListEmptyadd = "button_things_list_emptyadd";

    /// <summary>Identifies the sheet that explains smart things.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/ThingsExplainerPopup.cs.</remarks>
    public const string PopupThingsListExplain = "popup_things_list_explain";

    /// <summary>Identifies a thing's page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ScreenThingsThing = "screen_things_thing";

    /// <summary>Identifies going back from a thing's page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ButtonThingsThingBack = "button_things_thing_back";

    /// <summary>Identifies the menu of a thing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ButtonThingsThingMore = "button_things_thing_more";

    /// <summary>Identifies a thing's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string LabelThingsThingName = "label_things_thing_name";

    /// <summary>Identifies where a thing is, under its name, hidden when its tags do not say.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string LabelThingsThingPlace = "label_things_thing_place";

    /// <summary>Identifies whether a thing is online, in words.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string LabelThingsThingStatus = "label_things_thing_status";

    /// <summary>Identifies whether a thing is the user's own or shared with them.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string LabelThingsThingOwner = "label_things_thing_owner";

    /// <summary>Identifies the Readings tile of a thing that gives readings.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ButtonThingsThingReadings = "button_things_thing_readings";

    /// <summary>Identifies the Controls tile of a thing that can be controlled.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ButtonThingsThingControls = "button_things_thing_controls";

    /// <summary>Identifies the Chat tile of a thing, hidden for things with other things behind them and things behind another.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ButtonThingsThingChat = "button_things_thing_chat";

    /// <summary>Identifies the Share tile of a thing, which shows its code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ButtonThingsThingShare = "button_things_thing_share";

    /// <summary>Identifies a thing's latest readings, hidden until the thing has answered.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ControlThingsThingReadings = "control_things_thing_readings";

    /// <summary>Identifies one of a thing's latest readings, keyed by the value's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ItemThingsThingReading = "item_things_thing_reading";

    /// <summary>Identifies See all readings on a thing's page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ButtonThingsThingAllreadings = "button_things_thing_allreadings";

    /// <summary>Identifies when a thing's latest readings were read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string LabelThingsThingUpdated = "label_things_thing_updated";

    /// <summary>Identifies where a thing is, on a map and as an address, hidden when its tags do not say.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ControlThingsThingPlace = "control_things_thing_place";

    /// <summary>Identifies what a thing says about itself, hidden when it says nothing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ControlThingsThingDetails = "control_things_thing_details";

    /// <summary>Identifies one thing a thing says about itself, keyed by the tag's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ItemThingsThingDetail = "item_things_thing_detail";

    /// <summary>Identifies the Access card of the user's own thing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ControlThingsThingAccess = "control_things_thing_access";

    /// <summary>Identifies an answer given on this phone about a thing, keyed by the stored answer.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ItemThingsThingDecision = "item_things_thing_decision";

    /// <summary>Identifies resetting a thing's access.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ButtonThingsThingResetaccess = "button_things_thing_resetaccess";

    /// <summary>Identifies the menu of a thing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ThingMenuPopup.cs.</remarks>
    public const string PopupThingsThingMenu = "popup_things_thing_menu";

    /// <summary>Identifies adding a thing to My things, in its menu.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ThingMenuPopup.cs.</remarks>
    public const string ButtonThingsMenuAdd = "button_things_menu_add";

    /// <summary>Identifies removing a thing from My things, in its menu.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ThingMenuPopup.cs.</remarks>
    public const string ButtonThingsMenuRemove = "button_things_menu_remove";

    /// <summary>Identifies copying a thing's link, in its menu.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ThingMenuPopup.cs.</remarks>
    public const string ButtonThingsMenuCopylink = "button_things_menu_copylink";

    /// <summary>Identifies releasing the user's own thing, in its menu.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ThingMenuPopup.cs.</remarks>
    public const string ButtonThingsMenuRelease = "button_things_menu_release";

    /// <summary>Identifies the page where the owner of a thing answers a request to connect to it, read it or control it.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ScreenThingsAccess = "screen_things_access";

    /// <summary>Identifies closing an access request, which leaves it for later.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ButtonThingsAccessClose = "button_things_access_close";

    /// <summary>Identifies an access request that can't be answered any more.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ControlThingsAccessMissing = "control_things_access_missing";

    /// <summary>Identifies who asks, what, and about which thing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string LabelThingsAccessTitle = "label_things_access_title";

    /// <summary>Identifies the chip that says the one who asks has a verified ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string LabelThingsAccessVerified = "label_things_access_verified";

    /// <summary>Identifies when an access request was made.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string LabelThingsAccessAsked = "label_things_access_asked";

    /// <summary>Identifies the notice that an access request can be answered once the app is connected.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string LabelThingsAccessOffline = "label_things_access_offline";

    /// <summary>Identifies what allowing a request to connect lets them do.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string LabelThingsAccessConnecthint = "label_things_access_connecthint";

    /// <summary>Identifies the kinds of values someone may read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ControlThingsAccessTypes = "control_things_access_types";

    /// <summary>Identifies a kind of value someone may read, keyed by the kind.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ItemThingsAccessType = "item_things_access_type";

    /// <summary>Identifies the spinner while a thing's values or settings are asked for.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ControlThingsAccessLoading = "control_things_access_loading";

    /// <summary>Identifies the values or settings someone may read or change, by name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ControlThingsAccessNames = "control_things_access_names";

    /// <summary>Identifies a value or setting someone may read or change, keyed by its name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ItemThingsAccessName = "item_things_access_name";

    /// <summary>Identifies who an answer applies to.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ControlThingsAccessScopes = "control_things_access_scopes";

    /// <summary>Identifies a choice of who an answer applies to, keyed by the choice.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ItemThingsAccessScope = "item_things_access_scope";

    /// <summary>Identifies saying no to an access request.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ButtonThingsAccessDeny = "button_things_access_deny";

    /// <summary>Identifies allowing an access request.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ButtonThingsAccessAllow = "button_things_access_allow";

    /// <summary>Identifies all of a thing's readings.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ReadSensor/ReadSensorPage.xaml.</remarks>
    public const string ScreenThingsReadings = "screen_things_readings";

    /// <summary>Identifies going back from a thing's readings.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ReadSensor/ReadSensorPage.xaml.</remarks>
    public const string ButtonThingsReadingsBack = "button_things_readings_back";

    /// <summary>Identifies how reading a thing goes, in words.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ReadSensor/ReadSensorPage.xaml.</remarks>
    public const string LabelThingsReadingsStatus = "label_things_readings_status";

    /// <summary>Identifies the list of a thing's readings.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ReadSensor/ReadSensorPage.xaml.</remarks>
    public const string ControlThingsReadingsList = "control_things_readings_list";

    /// <summary>Identifies one of a thing's readings, keyed by the value's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ReadSensor/ReadSensorPage.xaml.</remarks>
    public const string ItemThingsReadingsValue = "item_things_readings_value";

    /// <summary>Identifies the page that adds a thing whose code was scanned.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewClaimThing/ViewClaimThingPage.xaml.</remarks>
    public const string ScreenThingsClaim = "screen_things_claim";

    /// <summary>Identifies going back from adding a thing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewClaimThing/ViewClaimThingPage.xaml.</remarks>
    public const string ButtonThingsClaimBack = "button_things_claim_back";

    /// <summary>Identifies what a thing's code says about it.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewClaimThing/ViewClaimThingPage.xaml.</remarks>
    public const string ControlThingsClaimDetails = "control_things_claim_details";

    /// <summary>Identifies the switch that lists an added thing in the directory.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewClaimThing/ViewClaimThingPage.xaml.</remarks>
    public const string InputThingsClaimFindable = "input_things_claim_findable";

    /// <summary>Identifies adding a scanned thing as the user's own.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewClaimThing/ViewClaimThingPage.xaml.</remarks>
    public const string ButtonThingsClaimAdd = "button_things_claim_add";

    /// <summary>Identifies the heading of the ID page: Your ID, or whose ID it is.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string LabelIdentityCardTitle = "label_identity_card_title";

    /// <summary>Identifies what the user's own ID is called: Personal ID or Basic ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdentityCard/IdentityCardView.xaml.</remarks>
    public const string LabelIdentityCardKind = "label_identity_card_kind";

    /// <summary>Identifies when a verified ID is valid until.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdentityCard/IdentityCardView.xaml.</remarks>
    public const string LabelIdentityCardValiduntil = "label_identity_card_validuntil";

    /// <summary>Namespaces the ID card, shared by the ID page and Show my ID, by its state key.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdentityCard/IdentityCardView.xaml.</remarks>
    public const string ControlIdentityCardSummary = "control_identity_card_summary";

    /// <summary>Identifies the ID page while it first reads the ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ControlIdentityCardLoading = "control_identity_card_loading";

    /// <summary>Identifies the notice on the ID page that the app is offline.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ControlIdentityCardOffline = "control_identity_card_offline";

    /// <summary>Identifies Show my ID on the ID page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardShowid = "button_identity_card_showid";

    /// <summary>Identifies Share on the ID page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardShare = "button_identity_card_share";

    /// <summary>Identifies the photos of the ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ControlIdentityCardPhotos = "control_identity_card_photos";

    /// <summary>Namespaces opening a photo of the ID by its attachment ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardPhoto = "button_identity_card_photo";

    /// <summary>Identifies the personal details of the ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ControlIdentityCardPersonal = "control_identity_card_personal";

    /// <summary>Identifies the organization details of the ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ControlIdentityCardOrganization = "control_identity_card_organization";

    /// <summary>Identifies the other details of the ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ControlIdentityCardOther = "control_identity_card_other";

    /// <summary>Identifies opening the technical details of the ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardTechnical = "button_identity_card_technical";

    /// <summary>Identifies the actions for the user's own ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ControlIdentityCardOwnactions = "control_identity_card_ownactions";

    /// <summary>Identifies renewing or changing the details of the user's ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardRenew = "button_identity_card_renew";

    /// <summary>Identifies moving the user's ID to a new phone.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardTransfer = "button_identity_card_transfer";

    /// <summary>Identifies reporting the user's ID as misused.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardReportmisused = "button_identity_card_reportmisused";

    /// <summary>Identifies the sheet with the technical details of an ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/IdTechnicalSheet.cs.</remarks>
    public const string PopupIdentityCardTechnical = "popup_identity_card_technical";

    /// <summary>Namespaces copying a technical detail of an ID by its property schema key.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/IdTechnicalSheet.cs.</remarks>
    public const string ButtonIdentityCardCopy = "button_identity_card_copy";

    /// <summary>Identifies the Show my ID page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ScreenIdentityShowid = "screen_identity_showid";

    /// <summary>Identifies the heading of the Show my ID page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string LabelIdentityShowidTitle = "label_identity_showid_title";

    /// <summary>Identifies closing the Show my ID page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ButtonIdentityShowidClose = "button_identity_showid_close";

    /// <summary>Identifies the code for the user's ID; a tap makes it bigger.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ImageIdentityShowidQr = "image_identity_showid_qr";

    /// <summary>Identifies the sheet that shares the user's ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShareIdSheet.cs.</remarks>
    public const string PopupIdentityShare = "popup_identity_share";

    /// <summary>Identifies sharing the code through the phone's share menu.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShareIdSheet.cs.</remarks>
    public const string ButtonIdentityShareSend = "button_identity_share_send";

    /// <summary>Identifies copying the link to the user's ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShareIdSheet.cs.</remarks>
    public const string ButtonIdentityShareCopy = "button_identity_share_copy";

    /// <summary>Identifies reading the application status again after it could not be read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusRetry = "button_kyc_status_retry";

    /// <summary>Identifies the line that says an answer covers all values or settings, shown when the thing's names are not known.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string LabelThingsAccessAllnames = "label_things_access_allnames";

    /// <summary>Identifies the sheet that asks before the user's ID is moved to a new phone.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdConfirmSheet.cs.</remarks>
    public const string PopupIdentityMove = "popup_identity_move";

    /// <summary>Identifies going ahead with moving the ID to a new phone.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdConfirmSheet.cs.</remarks>
    public const string ButtonIdentityMoveConfirm = "button_identity_move_confirm";

    /// <summary>Identifies not moving the ID to a new phone.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdConfirmSheet.cs.</remarks>
    public const string ButtonIdentityMoveCancel = "button_identity_move_cancel";

    /// <summary>Identifies the sheet that asks before the user's ID is reported as misused.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdConfirmSheet.cs.</remarks>
    public const string PopupIdentityReport = "popup_identity_report";

    /// <summary>Identifies going ahead with reporting the ID as misused, which blocks it.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdConfirmSheet.cs.</remarks>
    public const string ButtonIdentityReportConfirm = "button_identity_report_confirm";

    /// <summary>Identifies not reporting the ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdConfirmSheet.cs.</remarks>
    public const string ButtonIdentityReportCancel = "button_identity_report_cancel";

    /// <summary>Identifies the sheet that asks before the user starts over with a new ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdConfirmSheet.cs.</remarks>
    public const string PopupIdentityStartover = "popup_identity_startover";

    /// <summary>Identifies going ahead with removing the ID and starting over.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdConfirmSheet.cs.</remarks>
    public const string ButtonIdentityStartoverConfirm = "button_identity_startover_confirm";

    /// <summary>Identifies not starting over.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdConfirmSheet.cs.</remarks>
    public const string ButtonIdentityStartoverCancel = "button_identity_startover_cancel";

    /// <summary>Identifies the sheet that lists what someone gets before the user's ID is sent with a contact request or in a chat.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdSendSheet.cs.</remarks>
    public const string PopupIdentitySend = "popup_identity_send";

    /// <summary>Identifies "See what you share", on the sheet before the user's ID is sent.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdSendSheet.cs.</remarks>
    public const string ButtonIdentitySendShared = "button_identity_send_shared";

    /// <summary>Identifies the sheet that lists what the user's ID holds, opened from "See what you share".</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/OwnIdDetailsSheet.cs.</remarks>
    public const string PopupIdentityShared = "popup_identity_shared";

    /// <summary>Identifies the list of what the user's ID holds, on the sheet opened from "See what you share".</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/OwnIdDetailsSheet.cs.</remarks>
    public const string ControlIdentitySharedList = "control_identity_shared_list";

    /// <summary>Identifies going on to send the user's ID, which then asks for the PIN.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdSendSheet.cs.</remarks>
    public const string ButtonIdentitySendContinue = "button_identity_send_continue";

    /// <summary>Identifies not sending the user's ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdSendSheet.cs.</remarks>
    public const string ButtonIdentitySendCancel = "button_identity_send_cancel";

    /// <summary>Identifies the sheet that lists the user's older IDs.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/OlderIdsSheet.cs.</remarks>
    public const string PopupIdentityOlderids = "popup_identity_olderids";

    /// <summary>Namespaces an older ID on the sheet of older IDs by the ID's number.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/OlderIdsSheet.cs.</remarks>
    public const string ItemIdentityOlderids = "item_identity_olderids";

    /// <summary>Identifies Older IDs on Your ID, shown while the user has older IDs.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardOlderids = "button_identity_card_olderids";

    /// <summary>Identifies the notice on the ID page that the actions on the ID wait for the app to connect.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ControlIdentityCardConnecting = "control_identity_card_connecting";

    /// <summary>Identifies Your ID while the app has no ID for the user.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ControlIdentityCardEmpty = "control_identity_card_empty";

    /// <summary>Identifies opening the ID applications from Your ID while the app has no ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardApply = "button_identity_card_apply";

    /// <summary>Identifies the notice on Show my ID that the ID can't be shown now.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ControlIdentityShowidUnavailable = "control_identity_showid_unavailable";

    /// <summary>Identifies the banner that says the rest of a pushed request to read or control is still on its way, so it can't be answered yet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string LabelThingsAccessArriving = "label_things_access_arriving";

    /// <summary>Identifies the welcome step while an invite code or the start is being prepared.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string ControlOnboardingProviderBusy = "control_onboarding_provider_busy";

    /// <summary>Identifies "I have an invite code" on the welcome step, which shows the field for an invite code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string ButtonOnboardingProviderInvite = "button_onboarding_provider_invite";

    /// <summary>Identifies "From my old phone" on the welcome step, which shows how to move from an old phone.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string ButtonOnboardingProviderTransfer = "button_onboarding_provider_transfer";

    /// <summary>Identifies the invite code field and its message, shown after the user says they have a code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string ControlOnboardingProviderInvite = "control_onboarding_provider_invite";

    /// <summary>Identifies pasting an invite code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string ButtonOnboardingProviderPaste = "button_onboarding_provider_paste";

    /// <summary>Identifies the message that the invite code is not valid.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string LabelOnboardingProviderInviteError = "label_onboarding_provider_invite_error";

    /// <summary>Identifies the steps for moving from an old phone.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string LabelOnboardingProviderTransfer = "label_onboarding_provider_transfer";

    /// <summary>Identifies "Welcome to" above the app's name on the welcome step.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string LabelOnboardingProviderWelcome = "label_onboarding_provider_welcome";

    /// <summary>Identifies the app's name on the welcome step: the logo with "Access" beside it, read as "Welcome to Neuro-Access".</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string ControlOnboardingProviderBanner = "control_onboarding_provider_banner";

    /// <summary>Identifies Back from the invite code field, or from how to move from an old phone, to the ways to start.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/WelcomeStepView.xaml.</remarks>
    public const string ButtonOnboardingProviderBack = "button_onboarding_provider_back";

    /// <summary>Identifies what is wrong with the phone number.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string LabelOnboardingPhoneError = "label_onboarding_phone_error";

    /// <summary>Identifies the entry of the code sent by text message, shown once a code is sent.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string ControlOnboardingPhoneCode = "control_onboarding_phone_code";

    /// <summary>Identifies the title of the phone code entry.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string LabelOnboardingPhoneCodeTitle = "label_onboarding_phone_code_title";

    /// <summary>Identifies going back from the code to change the phone number.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string ButtonOnboardingPhoneChange = "button_onboarding_phone_change";

    /// <summary>Identifies the six boxes of the phone code, which a tap focuses for typing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string ControlOnboardingPhoneCodeDigits = "control_onboarding_phone_code_digits";

    /// <summary>Identifies the hidden entry that takes the phone code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string InputOnboardingPhoneCode = "input_onboarding_phone_code";

    /// <summary>Identifies the line shown while the phone code is checked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string ControlOnboardingPhoneCodeChecking = "control_onboarding_phone_code_checking";

    /// <summary>Identifies the message that the phone code was wrong.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string LabelOnboardingPhoneCodeWrong = "label_onboarding_phone_code_wrong";

    /// <summary>Identifies the message that the phone code has run out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string LabelOnboardingPhoneCodeExpired = "label_onboarding_phone_code_expired";

    /// <summary>Identifies the message that the phone code could not be checked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string LabelOnboardingPhoneCodeFailed = "label_onboarding_phone_code_failed";

    /// <summary>Identifies checking the phone code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string ButtonOnboardingPhoneVerify = "button_onboarding_phone_verify";

    /// <summary>Identifies the time left before a new phone code can be asked for.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string LabelOnboardingPhoneCodeWait = "label_onboarding_phone_code_wait";

    /// <summary>Identifies asking for a new phone code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string ButtonOnboardingPhoneResendCode = "button_onboarding_phone_resend_code";

    /// <summary>Identifies what is wrong with the email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string LabelOnboardingEmailError = "label_onboarding_email_error";

    /// <summary>Identifies the entry of the code sent by email, shown once a code is sent.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string ControlOnboardingEmailCode = "control_onboarding_email_code";

    /// <summary>Identifies the title of the email code entry.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string LabelOnboardingEmailCodeTitle = "label_onboarding_email_code_title";

    /// <summary>Identifies going back from the code to change the email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string ButtonOnboardingEmailChange = "button_onboarding_email_change";

    /// <summary>Identifies the six boxes of the email code, which a tap focuses for typing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string ControlOnboardingEmailCodeDigits = "control_onboarding_email_code_digits";

    /// <summary>Identifies the hidden entry that takes the email code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string InputOnboardingEmailCode = "input_onboarding_email_code";

    /// <summary>Identifies the line shown while the email code is checked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string ControlOnboardingEmailCodeChecking = "control_onboarding_email_code_checking";

    /// <summary>Identifies the message that the email code was wrong.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string LabelOnboardingEmailCodeWrong = "label_onboarding_email_code_wrong";

    /// <summary>Identifies the message that the email code has run out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string LabelOnboardingEmailCodeExpired = "label_onboarding_email_code_expired";

    /// <summary>Identifies the message that the email code could not be checked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string LabelOnboardingEmailCodeFailed = "label_onboarding_email_code_failed";

    /// <summary>Identifies checking the email code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string ButtonOnboardingEmailVerify = "button_onboarding_email_verify";

    /// <summary>Identifies the time left before a new email code can be asked for.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string LabelOnboardingEmailCodeWait = "label_onboarding_email_code_wait";

    /// <summary>Identifies the message that someone already has the username.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/NameEntryStepView.xaml.</remarks>
    public const string LabelOnboardingUsernameTaken = "label_onboarding_username_taken";

    /// <summary>Identifies the message that the username has characters it cannot have.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/NameEntryStepView.xaml.</remarks>
    public const string LabelOnboardingUsernameNotallowed = "label_onboarding_username_notallowed";

    /// <summary>Identifies picking the username offered instead.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/NameEntryStepView.xaml.</remarks>
    public const string ButtonOnboardingUsernameSuggestion = "button_onboarding_username_suggestion";

    /// <summary>Identifies the line shown while the account is created.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/NameEntryStepView.xaml.</remarks>
    public const string ControlOnboardingUsernameBusy = "control_onboarding_username_busy";

    /// <summary>Identifies the state where the app sets up the basic ID, with its spinner and title.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/CreateAccountStepView.xaml.</remarks>
    public const string ControlOnboardingAccountProgress = "control_onboarding_account_progress";

    /// <summary>Identifies the message that the basic ID could not be set up.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/CreateAccountStepView.xaml.</remarks>
    public const string ControlOnboardingAccountError = "control_onboarding_account_error";

    /// <summary>Identifies trying again to set up the basic ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/CreateAccountStepView.xaml.</remarks>
    public const string ButtonOnboardingAccountRetry = "button_onboarding_account_retry";

    /// <summary>Identifies what is wrong with the PIN.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/DefinePasswordStepView.xaml.</remarks>
    public const string LabelOnboardingPasswordError = "label_onboarding_password_error";

    /// <summary>Identifies how strong a PIN with letters is.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/DefinePasswordStepView.xaml.</remarks>
    public const string LabelOnboardingPasswordStrength = "label_onboarding_password_strength";

    /// <summary>Identifies the message that the repeated PIN is different.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/DefinePasswordStepView.xaml.</remarks>
    public const string LabelOnboardingPasswordMismatch = "label_onboarding_password_mismatch";

    /// <summary>Identifies the link that explains the fingerprint or face.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/BiometricsStepView.xaml.</remarks>
    public const string ButtonOnboardingBiometricsInfo = "button_onboarding_biometrics_info";

    /// <summary>Identifies the line that names the provider the user signs up with, shown once one is chosen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string LabelOnboardingPhoneProvider = "label_onboarding_phone_provider";

    /// <summary>Identifies going back from the phone number to the code sent to it, while the wait for a new code runs.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string ButtonOnboardingPhoneBacktocode = "button_onboarding_phone_backtocode";

    /// <summary>Identifies going back from the email address to the code sent to it, while the wait for a new code runs.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string ButtonOnboardingEmailBacktocode = "button_onboarding_email_backtocode";

    /// <summary>Identifies the sheet that names the provider, and for a move the account, before an invitation is applied.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ProviderConfirmSheet.cs.</remarks>
    public const string PopupOnboardingProviderConfirm = "popup_onboarding_provider_confirm";

    /// <summary>Identifies the provider named on the invitation sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ProviderConfirmSheet.cs.</remarks>
    public const string LabelOnboardingProviderConfirmProvider = "label_onboarding_provider_confirm_provider";

    /// <summary>Identifies the account named on the invitation sheet for a move from an old phone.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ProviderConfirmSheet.cs.</remarks>
    public const string LabelOnboardingProviderConfirmAccount = "label_onboarding_provider_confirm_account";

    /// <summary>Identifies continuing with the invitation, which applies it.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ProviderConfirmSheet.cs.</remarks>
    public const string ButtonOnboardingProviderConfirmContinue = "button_onboarding_provider_confirm_continue";

    /// <summary>Identifies cancelling the invitation, which applies nothing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ProviderConfirmSheet.cs.</remarks>
    public const string ButtonOnboardingProviderConfirmCancel = "button_onboarding_provider_confirm_cancel";

    /// <summary>Identifies the state where the provider checks the application for the basic ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/CreateAccountStepView.xaml.</remarks>
    public const string ControlOnboardingAccountWaiting = "control_onboarding_account_waiting";

    /// <summary>Identifies the state where setting up the basic ID waits for the phone to be online.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/CreateAccountStepView.xaml.</remarks>
    public const string ControlOnboardingAccountOffline = "control_onboarding_account_offline";

    /// <summary>Identifies the line that says setting up the basic ID takes longer than usual.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/CreateAccountStepView.xaml.</remarks>
    public const string LabelOnboardingAccountSlow = "label_onboarding_account_slow";

    /// <summary>Identifies showing or hiding the PIN while it is typed.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/DefinePasswordStepView.xaml.</remarks>
    public const string ButtonOnboardingPasswordVisibility = "button_onboarding_password_visibility";

    /// <summary>Identifies the offer to turn on notifications on the application status page; absent while notifications are on.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusNotifications = "control_kyc_status_notifications";

    /// <summary>Identifies turning notifications on from the application status page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusNotifications = "button_kyc_status_notifications";

    /// <summary>Identifies how many details are left to fix on the application status page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string LabelKycStatusLeft = "label_kyc_status_left";

    /// <summary>Identifies saying that details read from the document, scanned or from its chip, are wrong.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ButtonKycProcessChipwrong = "button_kyc_process_chipwrong";

    /// <summary>Identifies the photo and name card at the top of Check and send; absent when the form has no name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string ControlKycProcessHeader = "control_kyc_process_header";

    /// <summary>Identifies the name on the photo and name card of Check and send.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string LabelKycProcessName = "label_kyc_process_name";

    /// <summary>Identifies how many details are left to fix, in the summary's footer.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string LabelKycProcessLeft = "label_kyc_process_left";

    /// <summary>Identifies the sheet that offers to scan the document again or type the details in.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycChipDetailsSheet.cs.</remarks>
    public const string PopupKycChipdetails = "popup_kyc_chipdetails";

    /// <summary>Identifies scanning the document again, on the chip details sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycChipDetailsSheet.cs.</remarks>
    public const string ButtonKycChipdetailsScan = "button_kyc_chipdetails_scan";

    /// <summary>Identifies typing the details in instead of the chip, on the chip details sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycChipDetailsSheet.cs.</remarks>
    public const string ButtonKycChipdetailsType = "button_kyc_chipdetails_type";

    /// <summary>Identifies the sheet that asks before the app asks someone to show their ID, which sends the user's ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdRequestSheet.cs.</remarks>
    public const string PopupIdentityRequest = "popup_identity_request";

    /// <summary>Identifies "See what you share", on the sheet before an ID request.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdRequestSheet.cs.</remarks>
    public const string ButtonIdentityRequestShared = "button_identity_request_shared";

    /// <summary>Identifies going on with an ID request, which then asks for the PIN.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdRequestSheet.cs.</remarks>
    public const string ButtonIdentityRequestContinue = "button_identity_request_continue";

    /// <summary>Identifies not asking for the ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdRequestSheet.cs.</remarks>
    public const string ButtonIdentityRequestCancel = "button_identity_request_cancel";

    /// <summary>Identifies the sheet on the send page that offers to ask the recipient for their ID, to encrypt the message.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdRequestSheet.cs.</remarks>
    public const string PopupIdentityPaymentrequest = "popup_identity_paymentrequest";

    /// <summary>Identifies "See what you share", on the payment's ID request sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdRequestSheet.cs.</remarks>
    public const string ButtonIdentityPaymentrequestShared = "button_identity_paymentrequest_shared";

    /// <summary>Identifies going on to ask the payment's recipient for their ID, which then asks for the PIN.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdRequestSheet.cs.</remarks>
    public const string ButtonIdentityPaymentrequestContinue = "button_identity_paymentrequest_continue";

    /// <summary>Identifies not asking the payment's recipient for their ID; nothing is sent and the payment page keeps the message.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdRequestSheet.cs.</remarks>
    public const string ButtonIdentityPaymentrequestCancel = "button_identity_paymentrequest_cancel";

    /// <summary>Identifies adding the one who asks to the contacts, shown when the contacts do not have them.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ButtonThingsAccessAddcontact = "button_things_access_addcontact";

    /// <summary>Identifies the part of an access request that no longer waits, shown instead of the choices.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ControlThingsAccessAnswered = "control_things_access_answered";

    /// <summary>Identifies the line that says what was answered to an access request that no longer waits.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string LabelThingsAccessAnswered = "label_things_access_answered";

    /// <summary>Identifies the banner that says the rest of a pushed access request could not be loaded.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string LabelThingsAccessLost = "label_things_access_lost";

    /// <summary>Identifies choosing or clearing every kind of value and every name of a request to read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ButtonThingsAccessToggleread = "button_things_access_toggleread";

    /// <summary>Identifies choosing or clearing every setting of a request to control.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ButtonThingsAccessTogglecontrol = "button_things_access_togglecontrol";

    /// <summary>Identifies the line that says an answer with every name on also covers what the thing adds later.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string LabelThingsAccessFuturenames = "label_things_access_futurenames";

    /// <summary>Identifies what the app knows about the one who asks, from their own tags, hidden when it knows nothing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ControlThingsAccessCaller = "control_things_access_caller";

    /// <summary>Identifies a tag of the one who asks, keyed by the tag's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ItemThingsAccessCallerdetail = "item_things_access_callerdetail";

    /// <summary>Identifies removing an access request without answering it.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ButtonThingsAccessRemove = "button_things_access_remove";

    /// <summary>Identifies a thing's value on its row in My things: its main value from the last time its page read it, or how many things are behind it. Keyed by the stored thing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string LabelThingsListValue = "label_things_list_value";

    /// <summary>Identifies the Live chip on a thing's readings, shown while the page reads the thing again now and then.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string LabelThingsThingLive = "label_things_thing_live";

    /// <summary>Identifies the requests about the user's own thing that wait for an answer, on the thing's page, hidden while none wait.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ControlThingsThingRequests = "control_things_thing_requests";

    /// <summary>Identifies a request about the thing that waits for an answer, on the thing's page, keyed by its notification.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string ItemThingsThingRequest = "item_things_thing_request";

    /// <summary>Identifies what the thing asked about says about itself, on an access request, hidden when the app does not know it.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ControlThingsAccessThing = "control_things_access_thing";

    /// <summary>Identifies a tag of the thing asked about, on an access request, keyed by the tag's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ItemThingsAccessThingdetail = "item_things_access_thingdetail";

    /// <summary>Identifies asking the owner again to see when a thing in My things is online, in the thing's menu.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ThingMenuPopup.cs.</remarks>
    public const string ButtonThingsMenuFollow = "button_things_menu_follow";

    /// <summary>Identifies no longer seeing when a thing in My things is online, in the thing's menu.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ThingMenuPopup.cs.</remarks>
    public const string ButtonThingsMenuUnfollow = "button_things_menu_unfollow";

    /// <summary>Identifies the badge on a thing's Chat tile that counts its unread messages, hidden when none are unread.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ViewThing/ViewThingPage.xaml.</remarks>
    public const string LabelThingsThingChatunread = "label_things_thing_chatunread";

    /// <summary>Identifies the badge on a thing's row in My things that counts the requests about it that wait, keyed by the stored thing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/MyThings/MyThingsPage.xaml.</remarks>
    public const string LabelThingsListRequests = "label_things_list_requests";

    /// <summary>Identifies the note that an earlier application couldn't be continued, so a new one is sent.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/CreateAccountStepView.xaml.</remarks>
    public const string ControlOnboardingAccountRestarted = "control_onboarding_account_restarted";

    /// <summary>Identifies the card with the details of a setup problem for support.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/CreateAccountStepView.xaml.</remarks>
    public const string ControlOnboardingAccountDetails = "control_onboarding_account_details";

    /// <summary>Identifies the button that copies the details of a setup problem for support.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/CreateAccountStepView.xaml.</remarks>
    public const string ButtonOnboardingAccountCopy = "button_onboarding_account_copy";

    /// <summary>Identifies the operator's logo above the spinner while the basic ID is set up.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/CreateAccountStepView.xaml.</remarks>
    public const string ImageOnboardingAccountLogo = "image_onboarding_account_logo";

    /// <summary>Identifies showing the code of someone else's ID, to share it or copy its link.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardTheircode = "button_identity_card_theircode";

    /// <summary>Identifies the banner that says an answer was not confirmed in time, so only the same answer can be sent again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string LabelThingsAccessUnconfirmed = "label_things_access_unconfirmed";

    /// <summary>Identifies the line that says an answer for a token can only say no, shown while a token is chosen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string LabelThingsAccessTokendenyonly = "label_things_access_tokendenyonly";

    /// <summary>Identifies the row that lists the tokens not listed at first on an access request, so each can be told no.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Things/ThingAccess/ThingAccessPage.xaml.</remarks>
    public const string ButtonThingsAccessShowalltokens = "button_things_access_showalltokens";

    /// <summary>Identifies the notice on the ID page that the app could not check the ID shown.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ControlIdentityCardUnverified = "control_identity_card_unverified";

    /// <summary>Identifies the sheet that offers to start sign-up over with the provider an invite code chooses.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/StartOverSheet.cs.</remarks>
    public const string PopupOnboardingStartover = "popup_onboarding_startover";

    /// <summary>Identifies the provider named on the start-over sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/StartOverSheet.cs.</remarks>
    public const string LabelOnboardingStartoverProvider = "label_onboarding_startover_provider";

    /// <summary>Identifies the unfinished sign-up's account, which starting over discards.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/StartOverSheet.cs.</remarks>
    public const string LabelOnboardingStartoverAccount = "label_onboarding_startover_account";

    /// <summary>Identifies starting over with the provider, which sets the unfinished sign-up aside.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/StartOverSheet.cs.</remarks>
    public const string ButtonOnboardingStartoverConfirm = "button_onboarding_startover_confirm";

    /// <summary>Identifies cancelling the start-over sheet, which changes nothing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/StartOverSheet.cs.</remarks>
    public const string ButtonOnboardingStartoverCancel = "button_onboarding_startover_cancel";

    /// <summary>Identifies the notice that the website's sign-in request did not come in time.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Signatures/SignIn/SignInPage.xaml.</remarks>
    public const string LabelSignaturesSigninNoanswer = "label_signatures_signin_noanswer";

    /// <summary>Identifies the note above locked details of a form page that were read from the document's chip.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string LabelKycProcessLockedchip = "label_kyc_process_lockedchip";

    /// <summary>Identifies the note above locked details of a form page that were scanned from the document and whose chip is not read.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string LabelKycProcessLockedscan = "label_kyc_process_lockedscan";

    /// <summary>Identifies the note on the form's summary that the approved application waits for its final ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycProcessPage.xaml.</remarks>
    public const string LabelKycProcessFinishing = "label_kyc_process_finishing";

    /// <summary>Identifies Edit at the top of Notifications, which shows a remove button on every row.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ButtonMainNotificationsEdit = "button_main_notifications_edit";

    /// <summary>Identifies Done at the top of Notifications, which hides the remove buttons again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ButtonMainNotificationsDone = "button_main_notifications_done";

    /// <summary>Identifies the remove button on a row of Notifications while the list is edited, keyed by its notification.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ButtonMainNotificationsRemove = "button_main_notifications_remove";

    /// <summary>Identifies the remove action a swipe to the left shows on a row of Notifications, keyed by its notification.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ButtonMainNotificationsSwiperemove = "button_main_notifications_swiperemove";

    /// <summary>Identifies the banner at the top of Notifications that says what was removed last.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string LabelMainNotificationsUndo = "label_main_notifications_undo";

    /// <summary>Identifies Undo on the banner at the top of Notifications, which brings back what was removed last.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Notifications/NotificationsPage.xaml.</remarks>
    public const string ButtonMainNotificationsUndo = "button_main_notifications_undo";

    /// <summary>Identifies the Contacts tab.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/MainViewModel.cs.</remarks>
    public const string ButtonMainTabsContacts = "button_main_tabs_contacts";

    /// <summary>Identifies the Contracts row, at the top of More in the app on Home.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ButtonMainHomeContracts = "button_main_home_contracts";

    /// <summary>Identifies the number of contracts that need the user on Home's Contracts row.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string LabelMainHomeContractscount = "label_main_home_contractscount";

    /// <summary>Identifies Show more on Show my ID, which opens and closes every detail in the ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ButtonIdentityShowidMore = "button_identity_showid_more";

    /// <summary>Identifies the details of the ID on Show my ID, shown while Show more is open.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ControlIdentityShowidDetails = "control_identity_showid_details";

    /// <summary>Identifies the personal details of the ID on Show my ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ControlIdentityShowidPersonal = "control_identity_showid_personal";

    /// <summary>Identifies the organization details of the ID on Show my ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ControlIdentityShowidOrganization = "control_identity_showid_organization";

    /// <summary>Identifies the other details of the ID on Show my ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ControlIdentityShowidOther = "control_identity_showid_other";

    /// <summary>Identifies the about-this-ID details of the ID on Show my ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ControlIdentityShowidAbout = "control_identity_showid_about";

    /// <summary>Identifies the technical details of the ID on Show my ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ControlIdentityShowidTechnical = "control_identity_showid_technical";

    /// <summary>Namespaces the name of a detail of the ID on Show my ID by its property schema key.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string LabelIdentityShowidFieldname = "label_identity_showid_fieldname";

    /// <summary>Namespaces the value of a detail of the ID on Show my ID by its property schema key.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string LabelIdentityShowidFieldvalue = "label_identity_showid_fieldvalue";

    /// <summary>Identifies See all details on Show my ID, which opens the ID page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ButtonIdentityShowidAlldetails = "button_identity_showid_alldetails";

    /// <summary>Identifies the code made bigger over Show my ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ControlIdentityShowidLargecode = "control_identity_showid_largecode";

    /// <summary>Identifies the code made bigger on Show my ID; a tap closes it.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ImageIdentityShowidLargecode = "image_identity_showid_largecode";

    /// <summary>Identifies closing the code made bigger on Show my ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ButtonIdentityShowidLargecodeclose = "button_identity_showid_largecodeclose";

    /// <summary>Identifies sharing the user's ID from Show my ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ShowId/ShowIdPage.xaml.</remarks>
    public const string ButtonIdentityShowidShare = "button_identity_showid_share";

    /// <summary>Identifies when the person was born, on the ID card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdentityCard/IdentityCardView.xaml.</remarks>
    public const string LabelIdentityCardBorn = "label_identity_card_born";

    /// <summary>Identifies the person's nationality, on the ID card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdentityCard/IdentityCardView.xaml.</remarks>
    public const string LabelIdentityCardNationality = "label_identity_card_nationality";

    /// <summary>Identifies who verified the ID, on the ID card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdentityCard/IdentityCardView.xaml.</remarks>
    public const string LabelIdentityCardVerifiedby = "label_identity_card_verifiedby";

    /// <summary>Identifies the photo on the ID card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdentityCard/IdentityCardView.xaml.</remarks>
    public const string ImageIdentityCardPhoto = "image_identity_card_photo";

    /// <summary>Identifies the ID card on Home as a button; a tap shows the ID on Show my ID, or does what the card's button does when there is no ID to show.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ButtonMainHomeIdcard = "button_main_home_idcard";

    /// <summary>Identifies the progress shown while the page waits for a website's sign-in request.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Signatures/SignIn/SignInPage.xaml.</remarks>
    public const string ControlSignaturesSigninWaiting = "control_signatures_signin_waiting";

    /// <summary>Identifies telling the website's address again which ID signs in, after that failed.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Signatures/SignIn/SignInPage.xaml.</remarks>
    public const string ButtonSignaturesSigninRetry = "button_signatures_signin_retry";

    /// <summary>Identifies closing the waiting page and opening the scanner, after the website's sign-in request did not come.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Signatures/SignIn/SignInPage.xaml.</remarks>
    public const string ButtonSignaturesSigninScanagain = "button_signatures_signin_scanagain";

    /// <summary>Identifies the one warning on a signature request: sign only if you trust who is asking or started it, and whether they are in your contacts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Petitions/PetitionSignature/PetitionSignaturePage.xaml.</remarks>
    public const string LabelPetitionsSignatureWarning = "label_petitions_signature_warning";

    /// <summary>Identifies Read the contract under the title of each step of a new contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/NewContractPage.xaml.</remarks>
    public const string ButtonContractsNewRead = "button_contracts_new_read";

    /// <summary>Identifies the line under the title on a new contract's text that says whether everything is filled in.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/NewContractPage.xaml.</remarks>
    public const string LabelContractsNewReadingsubtitle = "label_contracts_new_readingsubtitle";

    /// <summary>Identifies a new contract's text with the values filled in so far, over the step it was opened from.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/PreviewView.xaml.</remarks>
    public const string ControlContractsNewReading = "control_contracts_new_reading";

    /// <summary>Identifies how many details a new contract's text still has to fill in; hidden when none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/PreviewView.xaml.</remarks>
    public const string LabelContractsNewReadingblanks = "label_contracts_new_readingblanks";

    /// <summary>Identifies closing a new contract's text, back to the step it was opened from.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/PreviewView.xaml.</remarks>
    public const string ButtonContractsNewReadingback = "button_contracts_new_readingback";

    /// <summary>Identifies In short on Check and create; hidden when there is no summary or key value.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/CheckView.xaml.</remarks>
    public const string ControlContractsNewInshort = "control_contracts_new_inshort";

    /// <summary>Namespaces the contract's sentences under a value on Fill in by the parameter's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/Resources/Templates/ObservableParameter.xaml.</remarks>
    public const string LabelContractsNewIncontract = "label_contracts_new_incontract";

    /// <summary>Namespaces what the template says about a role on Who signs by the role's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/RolesView.xaml.</remarks>
    public const string LabelContractsNewRoleincontract = "label_contracts_new_roleincontract";

    /// <summary>Identifies a payment service's logo strip on Add money.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/AddMoney/AddMoneyPage.xaml.</remarks>
    public const string ImageWalletAddLogo = "image_wallet_add_logo";

    /// <summary>Identifies the payment service's logo strip on the amount page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/BuyEDaler/BuyEDalerPage.xaml.</remarks>
    public const string ImageWalletAmountLogo = "image_wallet_amount_logo";

    /// <summary>Identifies the picked payment service's logo strip on Cash out.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/SellEDaler/SellEDalerPage.xaml.</remarks>
    public const string ImageWalletCashoutLogo = "image_wallet_cashout_logo";

    /// <summary>Identifies the card of the details on the KYC status screen: the Not confirmed yet row, which unfolds the details the automatic check could not confirm as chips, and the Already confirmed row under it. Absent when no detail is open, or while a review service works on the application.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusOpen = "control_kyc_status_open";

    /// <summary>Identifies the Already confirmed row, which shows or hides the confirmed details, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusConfirmed = "button_kyc_status_confirmed";

    /// <summary>Identifies the list of confirmed details, shown when unfolded, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusConfirmedlist = "control_kyc_status_confirmedlist";

    /// <summary>Identifies the Not confirmed yet row, which shows or hides the details that are not confirmed yet, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusUnconfirmed = "button_kyc_status_unconfirmed";

    /// <summary>Identifies the chips of the details that are not confirmed yet, shown when unfolded, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusUnconfirmedlist = "control_kyc_status_unconfirmedlist";

    /// <summary>Identifies the sheet that asks before the application is sent again without the details that are not confirmed yet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycSendAgainSheet.cs.</remarks>
    public const string PopupKycSendagain = "popup_kyc_sendagain";

    /// <summary>Identifies the list of the details left out, on the sheet that asks before the application is sent again.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycSendAgainSheet.cs.</remarks>
    public const string LabelKycSendagainDetails = "label_kyc_sendagain_details";

    /// <summary>Identifies sending the application again without the details that are not confirmed yet, on its sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycSendAgainSheet.cs.</remarks>
    public const string ButtonKycSendagainConfirm = "button_kyc_sendagain_confirm";

    /// <summary>Identifies closing the sheet that asks before the application is sent again, without sending it.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycSendAgainSheet.cs.</remarks>
    public const string ButtonKycSendagainCancel = "button_kyc_sendagain_cancel";

    /// <summary>Identifies the optional ways to confirm the user (review services and people), on the KYC status screen. Absent when none is offered.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusChoices = "control_kyc_status_choices";

    /// <summary>Namespaces a review service card on the KYC status screen by the service's type and identifier.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ItemKycStatusService = "item_kyc_status_service";

    /// <summary>Namespaces the logo strip of a review service card on the KYC status screen by the service's type and identifier.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ImageKycStatusServicelogo = "image_kyc_status_servicelogo";

    /// <summary>Identifies the row that offers people who know the user, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusPeople = "button_kyc_status_people";

    /// <summary>Identifies the section of the people and services the user asked, on the KYC status screen. Absent when nobody was asked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusAsked = "control_kyc_status_asked";

    /// <summary>Identifies the count of confirmations the server counts, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string LabelKycStatusAskedcount = "label_kyc_status_askedcount";

    /// <summary>Namespaces a row of a person or service the user asked, on the KYC status screen, by the petition ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ItemKycStatusAsked = "item_kyc_status_asked";

    /// <summary>Identifies the button that asks someone else to confirm the user, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusAskelse = "button_kyc_status_askelse";

    /// <summary>Identifies the state where a review service works on the application, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusServicewaiting = "control_kyc_status_servicewaiting";

    /// <summary>Identifies the button that opens the review service again, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusServiceopen = "button_kyc_status_serviceopen";

    /// <summary>Identifies the button that stops waiting for the review service, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusServicecancel = "button_kyc_status_servicecancel";

    /// <summary>Identifies the card that says the review service could not confirm the user, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusServicefailed = "control_kyc_status_servicefailed";

    /// <summary>Identifies the button that leaves the failure card and shows the ways to choose from, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusServicechoose = "button_kyc_status_servicechoose";

    /// <summary>Identifies the row in the Your application card that opens the form to send the application again without the open details, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusSendagain = "button_kyc_status_sendagain";

    /// <summary>Identifies the sheet about a review service.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycServiceSheet.cs.</remarks>
    public const string PopupKycService = "popup_kyc_service";

    /// <summary>Identifies the service's logo or icon on the sheet about a review service.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycServiceSheet.cs.</remarks>
    public const string ImageKycServiceLogo = "image_kyc_service_logo";

    /// <summary>Identifies the button that continues to the review service.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycServiceSheet.cs.</remarks>
    public const string ButtonKycServiceContinue = "button_kyc_service_continue";

    /// <summary>Identifies the button that closes the sheet about a review service without continuing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycServiceSheet.cs.</remarks>
    public const string ButtonKycServiceNotnow = "button_kyc_service_notnow";

    /// <summary>Identifies the sheet that offers the ways to ask people who know the user.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycAskPeopleSheet.cs.</remarks>
    public const string PopupKycAskpeople = "popup_kyc_askpeople";

    /// <summary>Identifies the row that asks someone in the contacts.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycAskPeopleSheet.cs.</remarks>
    public const string ButtonKycAskpeopleContacts = "button_kyc_askpeople_contacts";

    /// <summary>Identifies the row that scans someone's ID code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycAskPeopleSheet.cs.</remarks>
    public const string ButtonKycAskpeopleScan = "button_kyc_askpeople_scan";

    /// <summary>Identifies the sheet that asks if the user adds a confirmation to the application.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycAddReviewSheet.cs.</remarks>
    public const string PopupKycAddreview = "popup_kyc_addreview";

    /// <summary>Identifies the button that adds the confirmation.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycAddReviewSheet.cs.</remarks>
    public const string ButtonKycAddreviewAdd = "button_kyc_addreview_add";

    /// <summary>Identifies the button that keeps the confirmation for later.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycAddReviewSheet.cs.</remarks>
    public const string ButtonKycAddreviewLater = "button_kyc_addreview_later";

    /// <summary>Namespaces the state chip of the current application on the applications screen by ApplicationListRules.KeyOf.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsPage.xaml.</remarks>
    public const string LabelApplicationsCatalogState = "label_applications_catalog_state";

    /// <summary>Identifies the indicator shown while the earlier IDs are read, on the applications screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsPage.xaml.</remarks>
    public const string ControlApplicationsCatalogLoading = "control_applications_catalog_loading";

    /// <summary>Identifies the section of earlier IDs on the applications screen. Absent when there are none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsPage.xaml.</remarks>
    public const string ControlApplicationsCatalogEarlier = "control_applications_catalog_earlier";

    /// <summary>Namespaces an earlier ID row on the applications screen by its identity ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsPage.xaml.</remarks>
    public const string ItemApplicationsCatalogEarlier = "item_applications_catalog_earlier";

    /// <summary>Identifies the error shown when the applications to start can't be read, on the applications screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsPage.xaml.</remarks>
    public const string LabelApplicationsCatalogError = "label_applications_catalog_error";

    /// <summary>Identifies the button that loads more applications to start, on the applications screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsPage.xaml.</remarks>
    public const string ButtonApplicationsCatalogLoadmore = "button_applications_catalog_loadmore";

    /// <summary>Identifies the button that deletes the current application, which is not sent, after asking, on the applications screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Applications/Applications/ApplicationsPage.xaml.</remarks>
    public const string ButtonApplicationsCatalogDelete = "button_applications_catalog_delete";

    /// <summary>Identifies the quiet link that opens what the user sent while the application waits, outside review, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusSentdetails = "button_kyc_status_sentdetails";

    /// <summary>Identifies the Your application card on the KYC status screen while the application is in review, with rows to see what was sent, send it again without the open details and withdraw it. Absent in other states.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusApplication = "control_kyc_status_application";

    /// <summary>Identifies the See what you sent row in the Your application card on the KYC status screen, while the application is in review.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusSentrow = "button_kyc_status_sentrow";

    /// <summary>Identifies the Withdraw the application row in the Your application card on the KYC status screen, while the application is in review and can be withdrawn.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ButtonKycStatusWithdrawrow = "button_kyc_status_withdrawrow";

    /// <summary>Identifies stopping the user's Personal ID and going back to the basic ID, on Your ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ViewIdentity/ViewIdentityPage.xaml.</remarks>
    public const string ButtonIdentityCardStoppersonal = "button_identity_card_stoppersonal";

    /// <summary>Identifies the sheet that asks before the user stops using a Personal ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdConfirmSheet.cs.</remarks>
    public const string PopupIdentityStoppersonal = "popup_identity_stoppersonal";

    /// <summary>Identifies going ahead with stopping the Personal ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdConfirmSheet.cs.</remarks>
    public const string ButtonIdentityStoppersonalConfirm = "button_identity_stoppersonal_confirm";

    /// <summary>Identifies not stopping the Personal ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdConfirmSheet.cs.</remarks>
    public const string ButtonIdentityStoppersonalCancel = "button_identity_stoppersonal_cancel";

    /// <summary>Identifies the line on the stop sheet that says the new application is withdrawn too; absent when none waits.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/IdConfirmSheet.cs.</remarks>
    public const string LabelIdentityStoppersonalApplication = "label_identity_stoppersonal_application";

    /// <summary>Identifies the name, status and spinner of the review service that works on the application, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusActiveservice = "control_kyc_status_activeservice";

    /// <summary>Identifies the form page, which shows a form from a service or a thing.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/FormPage.xaml.</remarks>
    public const string ScreenFormsForm = "screen_forms_form";

    /// <summary>Identifies Close on the form page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/FormPage.xaml.</remarks>
    public const string ButtonFormsFormClose = "button_forms_form_close";

    /// <summary>Identifies the title of the form page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/FormPage.xaml.</remarks>
    public const string LabelFormsFormTitle = "label_forms_form_title";

    /// <summary>Namespaces the banner about the last send on the form page, by its tone.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/FormPage.xaml.</remarks>
    public const string ControlFormsFormResult = "control_forms_form_result";

    /// <summary>Identifies Try again under the banner on the form page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/FormPage.xaml.</remarks>
    public const string ButtonFormsFormRetry = "button_forms_form_retry";

    /// <summary>Identifies the button that continues elsewhere, such as in the browser, on the form page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/FormPage.xaml.</remarks>
    public const string ButtonFormsFormFallback = "button_forms_form_fallback";

    /// <summary>Identifies the row of tabs, one for each page of a form, on the form page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/FormPage.xaml.</remarks>
    public const string ControlFormsFormTabs = "control_forms_form_tabs";

    /// <summary>Namespaces a tab on the form page, by the page position in the form.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/FormPage.xaml.</remarks>
    public const string ItemFormsFormTab = "item_forms_form_tab";

    /// <summary>Identifies Undo my changes on the form page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/FormPage.xaml.</remarks>
    public const string ButtonFormsFormUndo = "button_forms_form_undo";

    /// <summary>Identifies the banner that counts the answers that need a fix, on the form page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/FormPage.xaml.</remarks>
    public const string LabelFormsFormErrors = "label_forms_form_errors";

    /// <summary>Identifies the send or apply button on the form page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/FormPage.xaml.</remarks>
    public const string ButtonFormsFormSubmit = "button_forms_form_submit";

    /// <summary>Identifies the spinner in the send button while the form page sends.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/FormPage.xaml.</remarks>
    public const string ControlFormsFormSending = "control_forms_form_sending";

    /// <summary>Namespaces the error under an answer on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldView.xaml.</remarks>
    public const string LabelFormsFieldError = "label_forms_field_error";

    /// <summary>Namespaces a one-line text, secret or chat address input on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string InputFormsFieldText = "input_forms_field_text";

    /// <summary>Namespaces the show or hide button of a secret on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string ButtonFormsFieldReveal = "button_forms_field_reveal";

    /// <summary>Namespaces Pick a contact of a chat address answer on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string ButtonFormsFieldContact = "button_forms_field_contact";

    /// <summary>Namespaces a number input on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string InputFormsFieldNumber = "input_forms_field_number";

    /// <summary>Namespaces the minus button of a number on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string ButtonFormsFieldDecrease = "button_forms_field_decrease";

    /// <summary>Namespaces the plus button of a number on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string ButtonFormsFieldIncrease = "button_forms_field_increase";

    /// <summary>Namespaces the switch of a yes-or-no answer on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string InputFormsFieldSwitch = "input_forms_field_switch";

    /// <summary>Namespaces the date picker of a date answer on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string InputFormsFieldDate = "input_forms_field_date";

    /// <summary>Namespaces the time picker of a time answer on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string InputFormsFieldTime = "input_forms_field_time";

    /// <summary>Namespaces the button that clears a date or time on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string ButtonFormsFieldClear = "button_forms_field_clear";

    /// <summary>Namespaces the hours input of a duration on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string InputFormsFieldHours = "input_forms_field_hours";

    /// <summary>Namespaces the minutes input of a duration on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string InputFormsFieldMinutes = "input_forms_field_minutes";

    /// <summary>Namespaces the seconds input of a duration on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string InputFormsFieldSeconds = "input_forms_field_seconds";

    /// <summary>Namespaces the colour field that opens the colour sheet on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string ButtonFormsFieldColor = "button_forms_field_color";

    /// <summary>Namespaces the editor of a longer text or chat addresses on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string InputFormsFieldMultiline = "input_forms_field_multiline";

    /// <summary>Namespaces an option of a choice shown in the form page, by the field variable and the option value.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string ItemFormsFieldOption = "item_forms_field_option";

    /// <summary>Namespaces the field that opens the option sheet of a choice on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string ButtonFormsFieldChoose = "button_forms_field_choose";

    /// <summary>Namespaces the locked box of a read-only answer on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string LabelFormsFieldReadonly = "label_forms_field_readonly";

    /// <summary>Namespaces fixed text from a form on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string LabelFormsFieldFixed = "label_forms_field_fixed";

    /// <summary>Namespaces an image that came inside a form on the form page, by the field variable.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormFieldTemplates.xaml.</remarks>
    public const string ImageFormsFieldMedia = "image_forms_field_media";

    /// <summary>Identifies the searchable sheet of options of a choice on the form page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormOptionSheet.cs.</remarks>
    public const string PopupFormsOptions = "popup_forms_options";

    /// <summary>Identifies the search input of the option sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormOptionSheet.cs.</remarks>
    public const string InputFormsOptionsSearch = "input_forms_options_search";

    /// <summary>Namespaces an option in the option sheet, by the field variable and the option value.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormOptionSheet.cs.</remarks>
    public const string ItemFormsOptionsOption = "item_forms_options_option";

    /// <summary>Identifies the text that no option matches the search, in the option sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormOptionSheet.cs.</remarks>
    public const string LabelFormsOptionsEmpty = "label_forms_options_empty";

    /// <summary>Identifies Done in the option sheet of several choices.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormOptionSheet.cs.</remarks>
    public const string ButtonFormsOptionsDone = "button_forms_options_done";

    /// <summary>Identifies the colour sheet of a colour answer on the form page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormColorSheet.cs.</remarks>
    public const string PopupFormsColor = "popup_forms_color";

    /// <summary>Identifies the colour code input of the colour sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormColorSheet.cs.</remarks>
    public const string InputFormsColorCode = "input_forms_color_code";

    /// <summary>Identifies the red slider of the colour sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormColorSheet.cs.</remarks>
    public const string InputFormsColorRed = "input_forms_color_red";

    /// <summary>Identifies the green slider of the colour sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormColorSheet.cs.</remarks>
    public const string InputFormsColorGreen = "input_forms_color_green";

    /// <summary>Identifies the blue slider of the colour sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormColorSheet.cs.</remarks>
    public const string InputFormsColorBlue = "input_forms_color_blue";

    /// <summary>Identifies the opacity slider of the colour sheet, for a colour with opacity.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormColorSheet.cs.</remarks>
    public const string InputFormsColorOpacity = "input_forms_color_opacity";

    /// <summary>Identifies Done in the colour sheet.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Forms/Fields/FormColorSheet.cs.</remarks>
    public const string ButtonFormsColorDone = "button_forms_color_done";

    /// <summary>Identifies the line that says the app reads the review service's questions, on the KYC status screen.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string LabelKycStatusServicequestions = "label_kyc_status_servicequestions";

    /// <summary>Identifies the contacts list's title: Contacts, or the short title of a pick, such as Send credits to.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string LabelContactsListTitle = "label_contacts_list_title";

    /// <summary>Identifies the line under a contact pick's title, which says what the pick is for and which contacts are listed.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string LabelContactsListSubtitle = "label_contacts_list_subtitle";

    /// <summary>Namespaces the one-line card that says the contacts list shows no one, by what it says.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contacts/MyContacts/MyContactsPage.xaml.</remarks>
    public const string LabelContactsListEmpty = "label_contacts_list_empty";

    /// <summary>Identifies the row for ID applications at the bottom of Home's ID card, keyed by the latest application's state, or none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ControlMainHomeApplicationrow = "control_main_home_applicationrow";

    /// <summary>Identifies the row for ID applications at the bottom of Home's ID card; a tap opens the list of applications.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string ButtonMainHomeApplicationrow = "button_main_home_applicationrow";

    /// <summary>Identifies the latest application and its state, in words, on the row for ID applications at the bottom of Home's ID card.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/HomePage.xaml.</remarks>
    public const string LabelMainHomeApplicationrowStatus = "label_main_home_applicationrowstatus";

    /// <summary>Identifies the Already confirmed part of the card of the details on the KYC status screen: the folded row that names the confirmed details, and the details when unfolded. Absent when nothing the user gave was confirmed or no detail is open.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusConfirmed = "control_kyc_status_confirmed";

    /// <summary>Namespaces a chip of a detail that is not confirmed yet, in the unfolded Not confirmed yet list on the KYC status screen, by the mapping of the detail or photo.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ItemKycStatusOpendetail = "item_kyc_status_opendetail";

    /// <summary>Namespaces a row of the unfolded confirmed details on the KYC status screen by the mapping of the detail or photo.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ItemKycStatusConfirmeddetail = "item_kyc_status_confirmeddetail";

    /// <summary>Identifies the step bar on the KYC status screen, which shows how far a sent application has come. Absent when no application runs.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Kyc/KycApplicationStatusPage.xaml.</remarks>
    public const string ControlKycStatusSteps = "control_kyc_status_steps";

    /// <summary>Identifies the I have read the contract box on Check and create; Create waits until it is ticked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/NewContractPage.xaml.</remarks>
    public const string InputContractsNewHaveread = "input_contracts_new_haveread";

    /// <summary>Identifies the text next to the I have read the contract box on Check and create, which ticks or unticks it.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/NewContractPage.xaml.</remarks>
    public const string ButtonContractsNewHaveread = "button_contracts_new_haveread";

    /// <summary>Identifies the banner on Fill in that says how many fields need a fix, or that a file is missing, and names the field; hidden when nothing needs a fix.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/ParametersView.xaml.</remarks>
    public const string LabelContractsNewFixes = "label_contracts_new_fixes";

    /// <summary>Identifies Show on the Fill in banner, which scrolls to the field it names.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/ParametersView.xaml.</remarks>
    public const string ButtonContractsNewFixesShow = "button_contracts_new_fixes_show";

    /// <summary>Identifies the row on a new contract's text that says how many details are not filled in yet and goes back to the first of them on Fill in; hidden when none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/PreviewView.xaml.</remarks>
    public const string ButtonContractsNewReadingmissing = "button_contracts_new_readingmissing";

    /// <summary>Identifies the card on Fill in that lists the values a new contract takes from signers' IDs; hidden when it takes none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/ParametersView.xaml.</remarks>
    public const string ControlContractsNewRolereferences = "control_contracts_new_rolereferences";

    /// <summary>Namespaces the rows of values from signers' IDs on Fill in by the parameter's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/Resources/Templates/ObservableParameter.xaml.</remarks>
    public const string ItemContractsNewRolereference = "item_contracts_new_rolereference";

    /// <summary>Identifies the card on Check that lists the values a new contract takes from signers' IDs; hidden when it takes none.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/CheckView.xaml.</remarks>
    public const string ControlContractsNewCheckrolereferences = "control_contracts_new_checkrolereferences";

    /// <summary>Namespaces the marks of encrypted values, values that aren't saved and values from signers' IDs in a contract's text and in the sentences under values, by the parameter's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Controls/Markdown/ContractMarkViews.cs.</remarks>
    public const string ButtonContractsTextDetail = "button_contracts_text_detail";

    /// <summary>Identifies the sheet about a marked detail of a contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractDetailSheet.cs.</remarks>
    public const string PopupContractsDetail = "popup_contracts_detail";

    /// <summary>Identifies OK on the sheet about a marked detail.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractDetailSheet.cs.</remarks>
    public const string ButtonContractsDetailOk = "button_contracts_detail_ok";

    /// <summary>Identifies the line under a contract's text that says details are hidden because the phone has no key; hidden when none is.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ViewContract/Views/PreviewView.xaml.</remarks>
    public const string LabelContractsViewHidden = "label_contracts_view_hidden";

    /// <summary>Namespaces the marks of places in a contract's text and in the sentences under values, which open the place on a map, by the parameter's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Controls/Markdown/ContractMarkViews.cs.</remarks>
    public const string ButtonContractsTextGeo = "button_contracts_text_geo";

    /// <summary>Namespaces the rows of places in the lists of a contract's values (Check, overview, details, sign page), which open the place on a map, by the parameter's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/Resources/Templates/ObservableParameter.xaml.</remarks>
    public const string ItemContractsValuesGeo = "item_contracts_values_geo";

    /// <summary>Identifies the sheet that shows a place of a contract on a map.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractGeoSheet.cs.</remarks>
    public const string PopupContractsGeo = "popup_contracts_geo";

    /// <summary>Identifies the map on the sheet that shows a place of a contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractGeoSheet.cs.</remarks>
    public const string ControlContractsGeoMap = "control_contracts_geo_map";

    /// <summary>Identifies Copy on the sheet that shows a place of a contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractGeoSheet.cs.</remarks>
    public const string ButtonContractsGeoCopy = "button_contracts_geo_copy";

    /// <summary>Identifies Share on the sheet that shows a place of a contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractGeoSheet.cs.</remarks>
    public const string ButtonContractsGeoShare = "button_contracts_geo_share";

    /// <summary>Namespaces the rows of people on a contract's overview, which open the person's sheet or Your ID, by the person's legal ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ViewContract/Views/OverviewView.xaml.</remarks>
    public const string ItemContractsPeople = "item_contracts_people";

    /// <summary>Namespaces the rows of people on the Check step of a new contract, which open the person's sheet or Your ID, by the person's legal ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/CheckView.xaml.</remarks>
    public const string ItemContractsCheckPerson = "item_contracts_check_person";

    /// <summary>Identifies the sheet about a person in a contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractPersonSheet.cs.</remarks>
    public const string PopupContractsPerson = "popup_contracts_person";

    /// <summary>Identifies View their ID on the sheet about a person in a contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractPersonSheet.cs.</remarks>
    public const string ButtonContractsPersonViewId = "button_contracts_person_view_id";

    /// <summary>Identifies Ask to see their ID on the sheet about a person in a contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractPersonSheet.cs.</remarks>
    public const string ButtonContractsPersonAskId = "button_contracts_person_ask_id";

    /// <summary>Identifies Signature details on the sheet about a person in a contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractPersonSheet.cs.</remarks>
    public const string ButtonContractsPersonSignature = "button_contracts_person_signature";

    /// <summary>Identifies Send them the contract again on the sheet about a person in a contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractPersonSheet.cs.</remarks>
    public const string ButtonContractsPersonSendAgain = "button_contracts_person_send_again";

    /// <summary>Identifies Message on the sheet about a person in a contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractPersonSheet.cs.</remarks>
    public const string ButtonContractsPersonMessage = "button_contracts_person_message";

    /// <summary>Identifies Copy legal ID on the sheet about a person in a contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractPersonSheet.cs.</remarks>
    public const string ButtonContractsPersonCopy = "button_contracts_person_copy";

    /// <summary>Identifies Open in another app on the sheet that shows a place of a contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractGeoSheet.cs.</remarks>
    public const string ButtonContractsGeoOpenMaps = "button_contracts_geo_open_maps";

    /// <summary>Identifies the button on the map of the sheet that shows a place of a contract, which moves the map back to the place.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ContractGeoSheet.cs.</remarks>
    public const string ButtonContractsGeoRecenter = "button_contracts_geo_recenter";

    /// <summary>Namespaces the chips under a contract's text that show a file from a signer's ID, such as a photo, and open it, by the parameter's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Controls/Markdown/ContractMarkViews.cs.</remarks>
    public const string ButtonContractsTextFile = "button_contracts_text_file";

    /// <summary>Namespaces the rows of files from signers' IDs in the lists of a contract's values (details, overview, sign page), which open the file, by the parameter's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/Resources/Templates/ObservableParameter.xaml.</remarks>
    public const string ItemContractsValuesFile = "item_contracts_values_file";

    /// <summary>Namespaces the rows of files of the user's own ID on the sign page, under From your ID, which open the file, by the parameter's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ViewContract/Views/SignView.xaml.</remarks>
    public const string ItemContractsSignFile = "item_contracts_sign_file";

    /// <summary>Identifies a contract attachment on the signing page by its parameter name or attachment ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ViewContract/Views/SignView.xaml.</remarks>
    public const string ItemContractsSignAttachment = "item_contracts_sign_attachment";

    /// <summary>Namespaces the rows of a token's file tags, which open the file, by the tag's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/TokenDetails/TokenDetailsPage.xaml.</remarks>
    public const string ItemWalletTokenFiletag = "item_wallet_token_filetag";

    /// <summary>Identifies the token's picture at the top of its details, the certificate or the live picture of its flow, which opens it full size.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/TokenDetails/TokenDetailsPage.xaml.</remarks>
    public const string ButtonWalletTokenPicture = "button_wallet_token_picture";

    /// <summary>Identifies the sheet that shows a picture a contract or a token holds, such as a photo from a signer's ID.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Files/EmbeddedFileSheet.cs.</remarks>
    public const string PopupSharedFile = "popup_shared_file";

    /// <summary>Identifies Close on the sheet that shows a picture a contract or a token holds.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Files/EmbeddedFileSheet.cs.</remarks>
    public const string ButtonSharedFileClose = "button_shared_file_close";

    /// <summary>Namespaces Choose file and Change on a file parameter on Fill in, by the parameter's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/Resources/Templates/ObservableParameter.xaml.</remarks>
    public const string ButtonContractsNewFile = "button_contracts_new_file";

    /// <summary>Identifies the line that says which file is being added while a new contract is created.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/LoadingView.xaml.</remarks>
    public const string LabelContractsNewUploading = "label_contracts_new_uploading";

    /// <summary>Identifies Try again when a file couldn't be added to a new contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/LoadingView.xaml.</remarks>
    public const string ButtonContractsNewUploadretry = "button_contracts_new_uploadretry";

    /// <summary>Identifies Choose another file when a file couldn't be added to a new contract.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/LoadingView.xaml.</remarks>
    public const string ButtonContractsNewUploadother = "button_contracts_new_uploadother";

    /// <summary>Identifies Finish later when a file couldn't be added to a new contract, which opens it unsigned.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/NewContract/Views/LoadingView.xaml.</remarks>
    public const string ButtonContractsNewUploadlater = "button_contracts_new_uploadlater";

    /// <summary>Namespaces the rows of a contract's files on its overview, which open the file, by the file parameter's name, or the file's attachment ID when no parameter names it.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ViewContract/Views/OverviewView.xaml.</remarks>
    public const string ItemContractsOverviewFile = "item_contracts_overview_file";

    /// <summary>Namespaces Add file on a missing file of a contract's overview, by the file parameter's name.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ViewContract/Views/OverviewView.xaml.</remarks>
    public const string ButtonContractsOverviewAddfile = "button_contracts_overview_addfile";

    /// <summary>Identifies the row under a contract's technical details that opens its machine-readable information in the XML page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Contracts/ViewContract/Views/OverviewView.xaml.</remarks>
    public const string ButtonContractsOverviewMachinereadable = "button_contracts_overview_machinereadable";

    /// <summary>Identifies the page that shows XML, such as a contract's file or machine-readable information, a token's definition or an XML note.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string ScreenWalletXmlviewer = "screen_wallet_xmlviewer";

    /// <summary>Identifies Back on the XML page, which goes up one level of the details before it leaves the page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string ButtonWalletXmlviewerBack = "button_wallet_xmlviewer_back";

    /// <summary>Identifies the title of the XML page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string LabelWalletXmlviewerTitle = "label_wallet_xmlviewer_title";

    /// <summary>Identifies Search in the header of the XML page, which opens the search field.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string ButtonWalletXmlviewerSearch = "button_wallet_xmlviewer_search";

    /// <summary>Identifies the search field of the XML page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string InputWalletXmlviewerSearch = "input_wallet_xmlviewer_search";

    /// <summary>Identifies the button that clears the search field of the XML page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string ButtonWalletXmlviewerClearsearch = "button_wallet_xmlviewer_clearsearch";

    /// <summary>Identifies Cancel beside the search field of the XML page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string ButtonWalletXmlviewerCancelsearch = "button_wallet_xmlviewer_cancelsearch";

    /// <summary>Identifies the Details tab of the XML page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string ButtonWalletXmlviewerDetailstab = "button_wallet_xmlviewer_detailstab";

    /// <summary>Identifies the XML tab of the XML page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string ButtonWalletXmlviewerXmltab = "button_wallet_xmlviewer_xmltab";

    /// <summary>Identifies the list of details, or of search matches, on the XML page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string ControlWalletXmlviewerDetails = "control_wallet_xmlviewer_details";

    /// <summary>Identifies the lines of the XML's text on the XML page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string ControlWalletXmlviewerText = "control_wallet_xmlviewer_text";

    /// <summary>Identifies the note on the XML page that the file isn't valid XML.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string LabelWalletXmlviewerNotvalid = "label_wallet_xmlviewer_notvalid";

    /// <summary>Identifies where a search is in the text on the XML page, such as 1 of 2.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string LabelWalletXmlviewerMatches = "label_wallet_xmlviewer_matches";

    /// <summary>Identifies the button that goes to the search match before on the XML page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string ButtonWalletXmlviewerPreviousmatch = "button_wallet_xmlviewer_previousmatch";

    /// <summary>Identifies the button that goes to the search match after on the XML page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string ButtonWalletXmlviewerNextmatch = "button_wallet_xmlviewer_nextmatch";

    /// <summary>Identifies Copy on the XML page, which copies the whole XML.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string ButtonWalletXmlviewerCopy = "button_wallet_xmlviewer_copy";

    /// <summary>Identifies Save or share on the XML page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Wallet/XmlViewer/XmlViewerPage.xaml.</remarks>
    public const string ButtonWalletXmlviewerShare = "button_wallet_xmlviewer_share";

    /// <summary>Identifies the row of a value that holds a picture in the details of the XML page, by where the picture is in the XML.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Controls/Xml/XmlView.xaml.</remarks>
    public const string ButtonWalletXmlviewerPicture = "button_wallet_xmlviewer_picture";

    /// <summary>Identifies the connection bar's action that shows why the server said no, and what to do.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/MainPage.xaml.</remarks>
    public const string ButtonMainTabsDetails = "button_main_tabs_details";

    /// <summary>Identifies the sheet that says the server paused connections from this network.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Connection/ServerRefusalSheet.cs.</remarks>
    public const string PopupMainRefusalPaused = "popup_main_refusal_paused";

    /// <summary>Identifies the sheet that says the server blocked connections from this network.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Connection/ServerRefusalSheet.cs.</remarks>
    public const string PopupMainRefusalBlocked = "popup_main_refusal_blocked";

    /// <summary>Identifies the sheet that says the account is turned off.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Connection/ServerRefusalSheet.cs.</remarks>
    public const string PopupMainRefusalTurnedoff = "popup_main_refusal_turnedoff";

    /// <summary>Identifies the sheet that says this phone lost access to the account.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Connection/ServerRefusalSheet.cs.</remarks>
    public const string PopupMainRefusalLostaccess = "popup_main_refusal_lostaccess";

    /// <summary>Identifies OK on the sheet about a paused connection.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Connection/ServerRefusalSheet.cs.</remarks>
    public const string ButtonMainRefusalOk = "button_main_refusal_ok";

    /// <summary>Identifies Email support on a sheet about why the server said no.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Connection/ServerRefusalSheet.cs.</remarks>
    public const string ButtonMainRefusalEmail = "button_main_refusal_email";

    /// <summary>Identifies Copy details on a sheet about why the server said no.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Connection/ServerRefusalSheet.cs.</remarks>
    public const string ButtonMainRefusalCopy = "button_main_refusal_copy";

    /// <summary>Identifies Check again on the sheets about a turned-off account and a phone that lost access.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Connection/ServerRefusalSheet.cs.</remarks>
    public const string ButtonMainRefusalCheckagain = "button_main_refusal_checkagain";

    /// <summary>Identifies Start over on this phone on the sheet about a phone that lost access.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Connection/ServerRefusalSheet.cs.</remarks>
    public const string ButtonMainRefusalStartover = "button_main_refusal_startover";

    /// <summary>Identifies the account on the sheet about a blocked network.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Connection/ServerRefusalSheet.cs.</remarks>
    public const string LabelMainRefusalAccount = "label_main_refusal_account";

    /// <summary>Identifies the network address on the sheet about a blocked network.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Connection/ServerRefusalSheet.cs.</remarks>
    public const string LabelMainRefusalNetwork = "label_main_refusal_network";

    /// <summary>Identifies when the block was first seen, on the sheet about a blocked network.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Popups/Connection/ServerRefusalSheet.cs.</remarks>
    public const string LabelMainRefusalSince = "label_main_refusal_since";

    /// <summary>Identifies the message that codes are paused for this network, on the phone number step.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string LabelOnboardingPhonePaused = "label_onboarding_phone_paused";

    /// <summary>Identifies the message that codes are blocked for this network, on the phone number step.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string LabelOnboardingPhoneBlocked = "label_onboarding_phone_blocked";

    /// <summary>Identifies Email support on the phone number step, while codes are blocked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string ButtonOnboardingPhoneEmailsupport = "button_onboarding_phone_emailsupport";

    /// <summary>Identifies Copy details for support on the phone number step, while codes are blocked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidatePhoneStepView.xaml.</remarks>
    public const string ButtonOnboardingPhoneCopydetails = "button_onboarding_phone_copydetails";

    /// <summary>Identifies the message that codes are paused for this network, on the email step.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string LabelOnboardingEmailPaused = "label_onboarding_email_paused";

    /// <summary>Identifies the message that codes are blocked for this network, on the email step.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string LabelOnboardingEmailBlocked = "label_onboarding_email_blocked";

    /// <summary>Identifies Email support on the email step, while codes are blocked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string ButtonOnboardingEmailEmailsupport = "button_onboarding_email_emailsupport";

    /// <summary>Identifies Copy details for support on the email step, while codes are blocked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/ValidateEmailStepView.xaml.</remarks>
    public const string ButtonOnboardingEmailCopydetails = "button_onboarding_email_copydetails";

    /// <summary>Identifies the message that signing up is paused for this network, on the username step.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/NameEntryStepView.xaml.</remarks>
    public const string LabelOnboardingUsernamePaused = "label_onboarding_username_paused";

    /// <summary>Identifies the message that signing up is blocked for this network, on the username step.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/NameEntryStepView.xaml.</remarks>
    public const string LabelOnboardingUsernameBlocked = "label_onboarding_username_blocked";

    /// <summary>Identifies Email support on the username step, while signing up is blocked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/NameEntryStepView.xaml.</remarks>
    public const string ButtonOnboardingUsernameEmailsupport = "button_onboarding_username_emailsupport";

    /// <summary>Identifies Copy details for support on the username step, while signing up is blocked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Onboarding/Views/NameEntryStepView.xaml.</remarks>
    public const string ButtonOnboardingUsernameCopydetails = "button_onboarding_username_copydetails";

    /// <summary>Identifies the Phone number row on Profile, which opens the change of the phone number.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsPhone = "button_main_settings_phone";

    /// <summary>Identifies the Email row on Profile, which opens the change of the email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Main/Settings/SettingsPage.xaml.</remarks>
    public const string ButtonMainSettingsEmail = "button_main_settings_email";

    /// <summary>Identifies the page that changes the phone number or email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string ScreenIdentityChangecontact = "screen_identity_changecontact";

    /// <summary>Identifies Back on the page that changes the phone number or email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string ButtonIdentityChangecontactBack = "button_identity_changecontact_back";

    /// <summary>Identifies the title of the page that changes the phone number or email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string LabelIdentityChangecontactTitle = "label_identity_changecontact_title";

    /// <summary>Identifies why a change gives a new ID, on the page that changes the phone number or email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string LabelIdentityChangecontactIntro = "label_identity_changecontact_intro";

    /// <summary>Identifies the phone number or email address the ID has now, on the change page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string LabelIdentityChangecontactCurrent = "label_identity_changecontact_current";

    /// <summary>Identifies why nothing can be changed now, on the page that changes the phone number or email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string LabelIdentityChangecontactBlocked = "label_identity_changecontact_blocked";

    /// <summary>Identifies the calling code of the new phone number, which opens the list of countries.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string ButtonIdentityChangecontactCountry = "button_identity_changecontact_country";

    /// <summary>Identifies the new phone number, after its calling code.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string InputIdentityChangecontactPhone = "input_identity_changecontact_phone";

    /// <summary>Identifies the new email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string InputIdentityChangecontactEmail = "input_identity_changecontact_email";

    /// <summary>Identifies the choice of the country of the phone number the user keeps, with a new email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string ButtonIdentityChangecontactChoosecountry = "button_identity_changecontact_choosecountry";

    /// <summary>Identifies what is wrong with what was typed, on the change page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string LabelIdentityChangecontactError = "label_identity_changecontact_error";

    /// <summary>Identifies the notice that the new ID gets another country, on the change page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string LabelIdentityChangecontactCountrynotice = "label_identity_changecontact_countrynotice";

    /// <summary>Identifies which details get a code, above Send code on the change page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string LabelIdentityChangecontactCodes = "label_identity_changecontact_codes";

    /// <summary>Identifies Send code on the page that changes the phone number or email address.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string ButtonIdentityChangecontactSend = "button_identity_changecontact_send";

    /// <summary>Identifies the message that the new ID is being checked, on the change page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string ControlIdentityChangecontactWorking = "control_identity_changecontact_working";

    /// <summary>Identifies the message that the check of the new ID takes longer than usual, on the change page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string ControlIdentityChangecontactSlow = "control_identity_changecontact_slow";

    /// <summary>Identifies Close while the check of the new ID takes longer than usual, on the change page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string ButtonIdentityChangecontactLeave = "button_identity_changecontact_leave";

    /// <summary>Identifies Stop the change, while the new ID is being checked.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string ButtonIdentityChangecontactStop = "button_identity_changecontact_stop";

    /// <summary>Identifies the message that the new ID is in use, on the change page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string LabelIdentityChangecontactApproved = "label_identity_changecontact_approved";

    /// <summary>Identifies Done after the new ID is in use, on the change page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string ButtonIdentityChangecontactDone = "button_identity_changecontact_done";

    /// <summary>Identifies the message that the new ID was not approved, on the change page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string LabelIdentityChangecontactRejected = "label_identity_changecontact_rejected";

    /// <summary>Identifies Try again after the new ID was not approved, on the change page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string ButtonIdentityChangecontactTryagain = "button_identity_changecontact_tryagain";

    /// <summary>Identifies Close after the new ID was not approved, on the change page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string ButtonIdentityChangecontactClose = "button_identity_changecontact_close";

    /// <summary>Identifies the message that the change could not be sent, on the change page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string LabelIdentityChangecontactFailed = "label_identity_changecontact_failed";

    /// <summary>Identifies Try again after the change could not be sent, on the change page.</summary>
    /// <remarks>Owner: NeuroAccessMaui/UI/Pages/Identity/ChangeContact/ChangeContactPage.xaml.</remarks>
    public const string ButtonIdentityChangecontactSendagain = "button_identity_changecontact_sendagain";

    private static readonly HashSet<string> dynamicPrefixes = new HashSet<string>(StringComparer.Ordinal)
    {
        ButtonContractsNewFile,
        ItemContractsOverviewFile,
        ButtonContractsOverviewAddfile,
        ItemContactsCardDetail,
        InputContactsEditPhone,
        ButtonContactsEditRemovephone,
        InputContactsEditEmail,
        ButtonContactsEditRemoveemail,
        ButtonKycImageCapture,
        ImageKycFieldPreview,
        ItemSettingsLanguageOption,
        ItemContractsNewRolereference,
        ButtonContractsTextDetail,
        ButtonContractsTextGeo,
        ItemContractsPeople,
        ItemContractsCheckPerson,
        ItemContractsValuesGeo,
        ButtonContractsTextFile,
        ItemContractsValuesFile,
        ItemContractsSignFile,
        ItemContractsSignAttachment,
        ItemWalletTokenFiletag,
        ButtonWalletXmlviewerPicture,
        ItemSharedPhonecountryOption,
        DevItemPlatformCatalogScenario,
        LabelIdentityCardFieldname,
        LabelIdentityCardFieldvalue,
        ItemApplicationsCatalogTemplate,
        ItemContactsListContact,
        ItemContactsListRequest,
        LabelContactsChatPeer,
        ItemContactsChatSent,
        ItemContactsChatReceived,
        ControlKycProcessPage,
        InputKycProcessField,
        LabelKycSummaryValue,
        ControlOnboardingProfileIdentity,
        ItemContactsExportContact,
        ItemContactsImportCard,
        ButtonMainChatsDecline,
        ButtonMainChatsJoin,
        ItemMainChatsRequest,
        ItemMainChatsChat,
        ItemGroupsInfoMember,
        ButtonGroupsInfoAddcontact,
        ButtonGroupsNewRemove,
        ItemGroupsNewPerson,
        InputGroupsEditField,
        ItemGroupsSharedGroup,
        ItemWalletMainToken,
        ItemWalletMainPayment,
        ItemWalletAddService,
        ControlMainHomeIdcard,
        ItemMainHomeNeedsyou,
        ItemContractsListContract,
        ItemContractsListRequest,
        ItemContractsListFamily,
        LabelContractsListGroup,
        LabelContractsListCount,
        ButtonContractsListMore,
        ControlMainSettingsIdcard,
        ItemMainNotificationsRequest,
        ItemMainNotificationsNotice,
        ItemKycProcessIssue,
        InputKycProcessKeep,
        ControlKycStatusState,
        ButtonKycStatusFix,
        ItemThingsListRequest,
        ItemThingsListThing,
        ItemThingsThingReading,
        ItemThingsThingDetail,
        ItemThingsThingDecision,
        ItemThingsAccessType,
        ItemThingsAccessName,
        ItemThingsAccessScope,
        ItemThingsReadingsValue,
        ControlIdentityCardSummary,
        ButtonIdentityCardPhoto,
        ButtonIdentityCardCopy,
        ItemIdentityOlderids,
        ItemThingsAccessCallerdetail,
        LabelThingsListValue,
        ItemThingsThingRequest,
        ItemThingsAccessThingdetail,
        LabelThingsListRequests,
        ButtonMainNotificationsRemove,
        ButtonMainNotificationsSwiperemove,
        LabelIdentityShowidFieldname,
        LabelIdentityShowidFieldvalue,
        LabelContractsNewIncontract,
        LabelContractsNewRoleincontract,
        ImageWalletAddLogo,
        ItemKycStatusService,
        ImageKycStatusServicelogo,
        ItemKycStatusAsked,
        LabelApplicationsCatalogState,
        ItemApplicationsCatalogEarlier,
        ControlFormsFormResult,
        ItemFormsFormTab,
        LabelFormsFieldError,
        InputFormsFieldText,
        ButtonFormsFieldReveal,
        ButtonFormsFieldContact,
        InputFormsFieldNumber,
        ButtonFormsFieldDecrease,
        ButtonFormsFieldIncrease,
        InputFormsFieldSwitch,
        InputFormsFieldDate,
        InputFormsFieldTime,
        ButtonFormsFieldClear,
        InputFormsFieldHours,
        InputFormsFieldMinutes,
        InputFormsFieldSeconds,
        ButtonFormsFieldColor,
        InputFormsFieldMultiline,
        ItemFormsFieldOption,
        ButtonFormsFieldChoose,
        LabelFormsFieldReadonly,
        LabelFormsFieldFixed,
        ImageFormsFieldMedia,
        ItemFormsOptionsOption,
        LabelContactsListEmpty,
        ControlMainHomeApplicationrow,
        ItemKycStatusOpendetail,
        ItemKycStatusConfirmeddetail,
        ControlKycConfirmcontactStep,
    };

    /// <summary>Gets retired identifiers that must never be assigned to another logical control.</summary>
    public static IReadOnlyCollection<string> Retired { get; } = Array.AsReadOnly(new string[]
    {
        "dev_component_text_button",
        "dev_component_composite_entry",
        "dev_preview",
        "dev_preview_diagnostics",
        "dev_preview_fullscreen",
        "dev_preview_simulate",
        "dev_preview_content",
        "dev_preview_back",
        "dev_catalog",
        "dev_catalog_search",
        "dev_catalog_section",
        "dev_catalog_category",
        "dev_catalog_area",
        "dev_catalog_subject",
        "popup_permission",
        "button_permission_skip",
        "popup_select_phone_country",
        "input_search_phone_country",
        "popup_select_language",
        "RotateImageButton",
        "screen_onboarding",
        "button_onboarding_existing_account",
        "button_back_onboarding",
        "button_onboarding_language",
        "screen_onboarding_id_provider",
        "label_onboarding_welcome_title",
        "input_invite_code",
        "button_onboarding_scan_qr",
        "button_id_provider_select_for_me",
        "screen_success",
        "label_onboarding_success_title",
        "button_continue_success",
        "screen_home",
        "button_home_settings",
        "image_home_banner",
        "button_apply_for_personal_id",
        "button_home_scan_qr",
        "button_home_show_id",
        "screen_create_account",
        "label_create_account_title",
        "screen_username",
        "input_username",
        "button_username_continue",
        "screen_phone_verification",
        "label_phone_verification_title",
        "button_select_phone_country",
        "input_phone_number",
        "button_send_phone_code",
        "screen_create_pin",
        "Password",
        "ConfirmPassword",
        "button_toggle_password_keyboard",
        "button_create_pin",
        "screen_email_verification",
        "label_email_verification_title",
        "input_email_address",
        "button_send_email_code",
        "button_resend_email_code",
        "screen_biometrics",
        "label_biometrics_title",
        "button_biometrics_later",
        "button_biometrics_enable",
        "screen_code_verification",
        "button_back_verification",
        "label_verification_code_title",
        "control_verification_code",
        "input_verification_code",
        "button_verify_code",
        "button_resend_verification_code",
        "option_language_",
        "screen_settings",
        "button_settings_change_pin",
        "button_settings_revoke_identity",
        "popup_pin_authentication",
        "input_authentication_pin",
        "button_authentication_pin_confirm",
        "option_phone_country_",
        "dev_catalog_",
        "screen_view_identity",
        "value_view_identity_name",
        "displayed_identity_",
        "screen_identity_applications",
        "button_current_identity_application",
        "button_available_identity_application",
        "identity_application_",
        "screen_kyc_process",
        "label_kyc_status_heading",
        "button_contacts_list_details",
        "button_contacts_list_chat",
        "label_wallet_main_tokensloading",
        "label_wallet_main_historyloading",
        "label_wallet_add_loading",
        "label_wallet_cashout_loading",
        "button_main_home_scanqr",
        "button_main_home_more",
        "screen_main_apps",
        "button_main_apps_contacts",
        "button_main_apps_back",
        "button_main_apps_identity",
        "label_main_home_needsyouempty",
        "control_kyc_process_contents",
        "label_identity_card_details",
        "image_identity_card_qr",
        "button_identity_card_startover",
        "popup_identity_confirm",
        "button_identity_confirm_yes",
        "button_identity_confirm_cancel",
        "label_things_access_moretokens",
        "label_petitions_signature_signinwarning",
        "button_kyc_process_scan",
        "button_main_tabs_contracts",
        "button_main_home_contacts",
        "label_main_home_contactscount",
        "button_main_chats_contacts",
        "label_identity_showid_name",
        "label_identity_showid_state",
        "control_identity_showid_shared",
        "button_identity_showid_scan",
        "button_signatures_signin_continue",
        "label_signatures_signin_warning",
        "control_signatures_signin_shared",
        "label_signatures_signin_sending",
        "label_signatures_signin_address",
        "label_petitions_signature_domainconfirmed",
        "label_petitions_signature_domainunconfirmed",
        "label_petitions_signature_notincontacts",
        "control_kyc_status_peers",
        "label_kyc_status_peers",
        "button_kyc_status_askcontact",
        "button_kyc_status_scanpeer",
        "button_kyc_status_suggested",
        "label_applications_catalog_currentstate",
        "label_applications_catalog_templatename",
        "label_applications_catalog_templatetype",
        "control_main_home_application",
        "label_main_home_applicationstatus",
        "label_main_home_applicationnews",
        "control_main_home_applicationsteps",
        "button_main_home_application",
        "button_main_home_renewal",
        "label_main_home_renewalstatus",
        "control_kyc_process_sent",
        "control_kyc_process_unvalidated",
        "button_kyc_process_reapply",
        "button_petitions_identity_later",
        "button_petitions_signature_later",
        "button_things_access_later",
        "button_contacts_request_notnow",
        "button_main_home_showidentity",
        "button_main_home_profile",
    });

    /// <summary>Creates a stable instance identity without collapsing punctuation or segment boundaries.</summary>
    /// <param name="Prefix">The catalogued dynamic namespace.</param>
    /// <param name="Keys">Stable schema or opaque record keys, never labels, indices or entered values.</param>
    /// <returns>The contextual identifier with reversible hexadecimal UTF-8 key segments.</returns>
    public static string ForKey(string Prefix, params string[] Keys)
    {
        ArgumentNullException.ThrowIfNull(Keys);
        if (!dynamicPrefixes.Contains(Prefix))
            throw new ArgumentException("The automation prefix is not registered.", nameof(Prefix));
        if (Keys.Length == 0 || Keys.Any(string.IsNullOrEmpty))
            throw new ArgumentException("Stable nonempty automation keys are required.", nameof(Keys));

        return Prefix + "_key_" + string.Join("_", Keys.Select(Key =>
            Convert.ToHexString(keyEncoding.GetBytes(Key)).ToLowerInvariant()));
    }
}
