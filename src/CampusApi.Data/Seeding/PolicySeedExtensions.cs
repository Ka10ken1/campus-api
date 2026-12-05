using CampusApi.Data.Seeding.Universities;
using CampusApi.Data.Entities.Policies;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Seeding;

public static class PolicySeedExtensions
{
    private static readonly DateTimeOffset FirstPublishedAt = new(2026, 11, 28, 0, 0, 0, TimeSpan.Zero);

    public static EntityTypeBuilder<Policy> SeedPolicies(this EntityTypeBuilder<Policy> builder)
    {
        builder.HasData(
            new Policy
            {
                Id = SeedIds.PrivacyPolicyV1Id,
                Type = PolicyType.PrivacyPolicy,
                Version = 1,
                PublishedAt = FirstPublishedAt,
                Content = PrivacyPolicyV1
            },
            new Policy
            {
                Id = SeedIds.TermsOfServiceV1Id,
                Type = PolicyType.TermsOfService,
                Version = 1,
                PublishedAt = FirstPublishedAt,
                Content = TermsOfServiceV1
            });

        return builder;
    }

    private const string PrivacyPolicyV1 =
        """
        <p>Campus is operated by [[OPERATOR_LEGAL_NAME]], [[OPERATOR_ADDRESS]] ("we", "us"). This policy explains what personal data we collect when you use the Campus app, why we collect it, who we share it with, and the choices you have. If you have questions, contact us at [[CONTACT_EMAIL]].</p>

        <h2>What we collect</h2>
        <h3>From your Google account</h3>
        <p>When you sign in with Google we receive your Google account identifier, name, email address, whether that email is verified, and your profile picture. We do not receive your Google password.</p>

        <h3>Your university details</h3>
        <ul>
          <li>The university email address you verify, and the one-time codes we send to it.</li>
          <li>Your university, field of study, degree level, start year and expected graduation year.</li>
        </ul>

        <h3>Your profile</h3>
        <p>Your display name, profile photo, bio, interests, the skills you can teach and want to learn, and your privacy settings.</p>

        <h3>What you create and share</h3>
        <ul>
          <li>Messages, reactions and files you send in direct chats and groups, and the groups you create or join.</li>
          <li>Connection requests, connections and the people you block.</li>
          <li>Study sessions, calendar events and reminders.</li>
          <li>Study plans, topics, questions, your practice answers and the files you attach to them.</li>
          <li>Reports you send about other users or messages.</li>
        </ul>

        <h3>From your device and use of the app</h3>
        <ul>
          <li>A push notification token, an app installation identifier and your device platform, so we can send you notifications.</li>
          <li>Your IP address and technical logs about requests to our servers, used for security, abuse prevention and fixing problems.</li>
          <li>Counts of how often you use features that have limits on your plan.</li>
        </ul>
        <p>We do not collect your device's location. Distances shown in the app are calculated from the locations of universities, not of people.</p>

        <h2>Why we use it</h2>
        <ul>
          <li><strong>To provide the service</strong>: create your account, verify that you are a student, show your profile, deliver messages and notifications, and run study plans and sessions.</li>
          <li><strong>To suggest people</strong>: match you with students by university, field of study, degree, start year, interests and skills, within the visibility settings each person chooses.</li>
          <li><strong>To keep Campus safe</strong>: prevent spam and abuse, review reports, and suspend accounts that break our Terms of Service.</li>
          <li><strong>To operate paid features</strong>: apply the limits and features of your plan.</li>
        </ul>
        <p>We process this data because it is necessary to provide the service you asked for, and, for safety and abuse prevention, because of our legitimate interest in keeping the community safe. We do not sell your personal data and we do not use it for advertising.</p>

        <h2>Who can see your information</h2>
        <ul>
          <li><strong>Other students</strong> can see your profile and enrollment according to your profile visibility setting: everyone, only students at your university, or nobody. People you block cannot find you.</li>
          <li><strong>People in a conversation</strong> can see the messages and files sent in it.</li>
          <li><strong>Our moderators</strong> can see reports, including the reported message, to handle them.</li>
        </ul>

        <h2>Service providers we use</h2>
        <p>We share data with these providers only so they can run parts of the service for us:</p>
        <ul>
          <li>Google, for sign-in.</li>
          <li>Google Firebase Cloud Messaging, to deliver push notifications.</li>
          <li>Cloudflare R2, to store the files and photos you upload.</li>
          <li>[[EMAIL_PROVIDER]], to send verification emails.</li>
          <li>[[HOSTING_PROVIDER]], which hosts our servers and database.</li>
        </ul>
        <p>Some of these providers may process data outside your country. Where they do, we rely on their contractual commitments to protect it.</p>

        <h2>How long we keep it</h2>
        <ul>
          <li>Your data is kept while your account exists.</li>
          <li>If you delete your account, it is hidden right away and you have 30 days to change your mind by signing in again. After 30 days your account is erased: your profile, university emails, enrollments, connections, study plans, calendar and uploaded files are deleted, your name is replaced with "Deleted user", and the messages you sent are removed and shown to others as deleted.</li>
          <li>Reports about you or from you, and the actions moderators took on them, are kept after erasure where needed to keep the community safe and to meet legal obligations.</li>
          <li>Unverified university emails are removed after 7 days, unused uploads after 1 day, and expired sign-in sessions are removed regularly.</li>
          <li>Technical logs are kept for [[LOG_RETENTION_PERIOD]].</li>
        </ul>

        <h2>Your rights</h2>
        <p>You can view and correct most of your information in the app, change your privacy settings, deactivate your account, or delete it from Settings. You can also ask us for a copy of your data, to correct or erase it, or to restrict or object to how we use it, by writing to [[CONTACT_EMAIL]]. You have the right to complain to [[DATA_PROTECTION_AUTHORITY]].</p>

        <h2>Security</h2>
        <p>All traffic between the app and our servers is encrypted. Sign-in tokens and verification codes are stored only as hashes, and uploaded files can only be read through short-lived links. No system is perfectly secure, but we work to protect your data and will tell you if a breach affects you as required by law.</p>

        <h2>Age</h2>
        <p>Campus is for university students aged [[MINIMUM_AGE]] or older.</p>

        <h2>Changes to this policy</h2>
        <p>When we change this policy we publish a new version with a new date, and the app asks you to review and accept it before you continue.</p>
        """;

    private const string TermsOfServiceV1 =
        """
        <p>These terms are an agreement between you and [[OPERATOR_LEGAL_NAME]], [[OPERATOR_ADDRESS]] ("we", "us") for your use of the Campus app. By creating an account or using Campus you accept these terms and our Privacy Policy. If you do not accept them, do not use Campus.</p>

        <h2>Who can use Campus</h2>
        <ul>
          <li>You must be at least [[MINIMUM_AGE]] years old and a student at a university supported by Campus.</li>
          <li>You must verify a university email address that belongs to you, and keep your enrollment details accurate.</li>
          <li>You may have only one account, and you may not use Campus if we have suspended you before.</li>
        </ul>

        <h2>Your account</h2>
        <p>You sign in with your Google account and are responsible for keeping it secure. You are responsible for what happens under your Campus account. Tell us at [[CONTACT_EMAIL]] if you think someone else has used it.</p>

        <h2>How you may use Campus</h2>
        <p>Campus is for students to meet, study and collaborate. You agree not to:</p>
        <ul>
          <li>harass, threaten, bully or discriminate against anyone;</li>
          <li>send spam, unsolicited advertising or bulk messages;</li>
          <li>impersonate another person or misrepresent your university or studies;</li>
          <li>share sexual content, violent content, hate speech or anything illegal;</li>
          <li>share other people's personal information without their permission;</li>
          <li>share content that infringes someone else's copyright or other rights, including exam material you are not allowed to share;</li>
          <li>use Campus to cheat in a way your university prohibits;</li>
          <li>scrape, copy or collect other users' data, or access Campus by automated means;</li>
          <li>interfere with, overload or try to break the security of the service.</li>
        </ul>

        <h2>Your content</h2>
        <p>You keep ownership of the messages, files, study plans and other content you create. You give us a non-exclusive, worldwide, royalty-free licence to store, process and show that content only as needed to operate Campus for you and the people you share it with. This licence ends when your content is deleted, except for copies we must keep for safety or legal reasons as described in the Privacy Policy. You are responsible for the content you share and confirm you have the right to share it.</p>

        <h2>Safety and moderation</h2>
        <p>You can block people and report users or messages. We review reports and may remove content, limit features, or suspend or end accounts that break these terms or put others at risk, with or without notice. We are not obliged to monitor all content, and we are not responsible for what other users say or do.</p>

        <h2>Plans and paid features</h2>
        <p>Campus offers a free plan with limits and may offer paid plans with more features. The price, billing period and renewal terms of a paid plan are shown before you buy. Purchases made through the App Store or Google Play are also subject to their terms, and refunds are handled under their policies unless the law requires otherwise. We may change what plans include, and will tell you in advance if a change affects a plan you have paid for.</p>

        <h2>Deactivating and deleting your account</h2>
        <p>You can deactivate your account at any time and come back by signing in again. You can also delete it from Settings: it is hidden immediately and erased after 30 days unless you sign in again before then. We may suspend or end your account if you break these terms.</p>

        <h2>The service is provided as is</h2>
        <p>We work to keep Campus available and reliable, but we provide it "as is" and "as available", without guarantees that it will be uninterrupted, error-free, or that people you meet through it are who they say they are. Take care when meeting people in person.</p>

        <h2>Liability</h2>
        <p>To the extent the law allows, we are not liable for indirect or consequential losses, lost data, or the actions of other users. Nothing in these terms limits liability that cannot be limited by law.</p>

        <h2>Changes to these terms</h2>
        <p>When we change these terms we publish a new version with a new date, and the app asks you to review and accept it before you continue. If you do not accept, you can delete your account.</p>

        <h2>Law and disputes</h2>
        <p>These terms are governed by the laws of [[GOVERNING_LAW]]. Disputes will be handled by the courts of [[JURISDICTION]], unless the law of your country gives you the right to bring them elsewhere.</p>

        <h2>Contact</h2>
        <p>Questions about these terms: [[CONTACT_EMAIL]].</p>
        """;
}
