using AppointmentsWebApplication.Models;
using Mysqlx;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Web;
using AppointmentsWebApplication.GlobalData;
using System.Runtime.CompilerServices;

namespace AppointmentsWebApplication.Services
{
    public enum EmailErrors : int
    { 
        SMTPServerError,
        SMTPPortError,
        SenderNameError,
        SenderPasswordError,
        SenderTimeoutError,
        SenderAddressError,
        RecipientAddressError,
        SubjectError,
        ContentError
    }
    public class MailSender
    {
        private static readonly string[] Errors = {
                                            "SMTP Server",
                                            "SMTP Port",
                                            "Email Sender Name",
                                            "Email Sender Password",
                                            "Email Sender Timeout",
                                            "Email Sender Address",
                                            "Email Recipient Address",
                                            "Email Subject",
                                            "Email Content"
                                           };
        private const string ERROR_TEMPLATE = "{0} is not defined!";
        private const string SEND_MAIL_FAIL = "Sending Email ERROR: ";
        private const string CONTENT_SEPAR = ";";
        private const string NEW_LINE_TEXT = "\n";
        private const string NEW_LINE_HTML = "<br/>";

        public static bool DisplayData
        {
            get;
            set;
        }

        public static string SmtpServer // SMTP Server Name
        {
            get;
            set;
        }

        public static int SmtpPort      // SMTP Port
        {
            get;
            set;
        }

        public static bool SSL          // Is SSL in use
        {
            get;
            set;
        }

        public static string MailSenderName // Sender User Name
        {
            get;
            set;
        }

        public static string Password   // Sender Password
        {
            get;
            set;
        }

        public static string MailFrom   // Sender Email Address
        {
            get;
            set;
        }

        public static string[] MailTo     // Recepient Email Address
        {
            get;
            set;
        }

        public static string[] MailCc
        {
            get;
            set;
        }

        public static string[] MailBcc
        {
            get;
            set;
        }

        public static string MailSubject    // Recepient Email Subject
        {
            get;
            set;
        }

        public static string MailContent    // Recepient Email Content
        {
            get;
            set;
        }

        public static int Timeout           // Sender Timeout
        {
            get;
            set;
        }

        public static bool IsBodyHtml       // Is HTML Content
        {
            get;
            set;
        }

        public static bool IsSendEmail       // Is to send Email
        {
            get;
            set;
        }

        public static void SendEmail(List<ErrorLog> errors)
        {
            foreach (ErrorLog error in errors)
            {
                RetrieveEmailMessageData(error);
                if (!CheckEmailData() || !OnSendEmail())
                {
                    //LogFileLogic.WriteToErrorLog("Failed to send email.");
                }
                else
                {
                }
            }
        }

        private static bool OnSendEmail()
        {
            bool status = true;
            string error = null;
            string[] MailAttachments = new[] { "" };  // add attachment if any

            //Mail Message
            using (MailMessage message = new MailMessage())
            {
                //Mail Address
                message.From = new MailAddress(MailFrom, MailSenderName, System.Text.Encoding.UTF8);
                message.Sender = new MailAddress(MailFrom, MailSenderName, System.Text.Encoding.UTF8); // OPTIONAL
                //message.ReplyTo = new MailAddress(MailFrom);
                //receiver email id

                if (MailTo != null && MailTo.Length > 0)
                {
                    foreach (string mailTo in MailTo)
                    {
                        if (!string.IsNullOrEmpty(mailTo.Trim()))
                            message.To.Add(mailTo.Trim());
                    }
                }
                // CC - NOT USED
                if (MailCc != null && MailCc.Length > 0)
                {
                    foreach (string mailTo in MailCc)
                    {
                        if (!string.IsNullOrEmpty(mailTo.Trim()))
                            message.CC.Add(mailTo.Trim());
                    }
                }
                //BCC
                if (MailBcc != null && MailBcc.Length > 0)
                {
                    foreach (string mailTo in MailBcc)
                    {
                        if (!string.IsNullOrEmpty(mailTo.Trim()))
                            message.Bcc.Add(mailTo.Trim());
                    }
                }
                try
                {
                    //subject of the email
                    message.Subject = string.Format(MailSubject,
                        DateTime.Now.ToShortDateString(), DateTime.Now.ToLongTimeString());
                    message.IsBodyHtml = IsBodyHtml;
                    //add the body of the email
                    if (!string.IsNullOrEmpty(MailContent))
                    {
                        string contentTemplate = (message.IsBodyHtml) ?
                            (MailContent.Replace(CONTENT_SEPAR, NEW_LINE_HTML)) :
                            (MailContent.Replace(CONTENT_SEPAR, NEW_LINE_TEXT));
                        message.Body = string.Format(contentTemplate, MailContent);
                    }

                    //deciding for the attachment
                    if (MailAttachments != null && MailAttachments.Length != 0)
                    {
                        foreach (string attachment in MailAttachments)
                        {
                            if (!string.IsNullOrEmpty(attachment))
                            {
                                if (File.Exists(attachment.Trim()))
                                {
                                    message.Attachments.Add(new Attachment(attachment.Trim()));
                                }
                            }
                        }
                    }
                }
                catch (ArgumentException ex)
                {
                    error = ex.Message;
                }
                catch (NullReferenceException ex)
                {
                    error = ex.Message;
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }

                if (!string.IsNullOrEmpty(error))
                {
                    if (message != null)
                    {
                        message.Dispose();
                    }
                    return false;
                }

                /* // OPTIONAL PART :
                //message.BodyEncoding = System.Text.Encoding.ASCII;  // System.Text.Encoding.UTF8;
                //message.Priority = MailPriority.High;    // MailPriority.Normal;
                //message.SubjectEncoding = System.Text.Encoding.UTF8;
                //message.DeliveryNotificationOptions = DeliveryNotificationOptions.OnFailure | DeliveryNotificationOptions.OnSuccess;
                */ // END OPTIONAL PART

                //SMTP client
                using (SmtpClient client = new SmtpClient(SmtpServer)) // working smtp account
                {
                    client.Host = SmtpServer;
                    client.Port = SmtpPort;  // usually 25 or 587

                    //credentials to login in to Gmail account
                    client.UseDefaultCredentials = false;   // IMPORTANT NOTE: this statement has to be declared BEFORE
                    // Credentials definition BUT NOT AFTER. Otherwise, Credentials
                    // value will be set to null that will cause exception !!!
                    //if (Global.SSL) // condition added for TEST
                    client.Credentials = new NetworkCredential(MailSenderName, Password);
                    // ADDED FOR TEST
                    //else
                    //    client.Credentials = new NetworkCredential(Global.MailSender, "");
                    // END TEST
                    client.DeliveryMethod = SmtpDeliveryMethod.Network;
                    //enabled SSL
                    client.EnableSsl = SSL;
                    //set timeout:
                    client.Timeout = Timeout;

                    if (!CheckConditionSSL(SSL, MailSenderName, Password))
                    {
                        status = false;
                    }

                    try
                    {
                        //Send an email
                        if (status)
                        {
                            client.Send(message);
                        }
                    }
                    catch (SmtpFailedRecipientsException ex)
                    {
                        if (!string.IsNullOrEmpty(ex.Message))
                        {
                            error = SEND_MAIL_FAIL + ex.Message.ToString();
                        }
                    }
                    catch (SmtpException ex)
                    {
                        if (!string.IsNullOrEmpty(ex.Message))
                        {
                            error = SEND_MAIL_FAIL + ex.Message.ToString();
                        }
                    }
                    catch (Exception ex)
                    {
                        if (!string.IsNullOrEmpty(ex.Message))
                        {
                            error = SEND_MAIL_FAIL + ex.Message.ToString();
                        }
                    }
                    finally
                    {
                        if (!string.IsNullOrEmpty(error))
                        {
                            status = false;
                            int pos = -1;
                            if ((pos = error.IndexOf(" Learn")) != -1)
                            {
                                error = error.Remove(pos);
                            }
                            //LogFileLogic.WriteToErrorLog(error);
                        }
                    } //end of catch
                }
            }

            return status;
        }

        private static bool CheckConditionSSL(bool ssl, string senderName, string password)
        {
            if (ssl && (string.IsNullOrEmpty(senderName) || string.IsNullOrEmpty(password)))
                return false;

            return true;
        }

        private static bool CheckEmailData()
        {
            int errCode = -1;
            if (string.IsNullOrEmpty(SmtpServer))
            {
                errCode = (int) EmailErrors.SMTPServerError;
            }
            if (SmtpPort <= 0) 
            {
                errCode = (int) EmailErrors.SMTPPortError;
            }
            if (string.IsNullOrEmpty(MailSenderName))
            {
                errCode = (int) EmailErrors.SenderNameError;
            }
            if (SSL && string.IsNullOrEmpty(Password))
            {
                errCode = (int) EmailErrors.SenderPasswordError;
            }
            if (Timeout <= 0)
            { 
                errCode = (int) EmailErrors.SenderTimeoutError;
            }
            if (string.IsNullOrEmpty(MailFrom))
            {
                errCode = (int) EmailErrors.SenderAddressError;
            }
            if (MailTo == null || MailTo.Length == 0)
            {
                errCode = (int) EmailErrors.RecipientAddressError;
            }
            if (string.IsNullOrEmpty(MailSubject))
            {
                errCode = (int) EmailErrors.SubjectError;
            }
            if (string.IsNullOrEmpty(MailContent))
            {
                errCode = (int) EmailErrors.ContentError;
            }

            if (errCode != -1)
            {
                //LogFileLogic.WriteToLog(string.Format(ERROR_TEMPLATE, Errors[errCode]));
                return false;
            }

            return true;
        }

        private static void RetrieveEmailMessageData(ErrorLog error)
        {
            //MailSender.SmtpServer
            //error.
            //int port = MailSettings.PRIMARY_PORT;
        }
    }
}