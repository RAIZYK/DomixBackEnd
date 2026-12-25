using Microsoft.AspNetCore.Identity;

namespace IdentityService.Services
{
    public class UkrainianIdentityErrorDescriber : IdentityErrorDescriber
    {
        private static IdentityError Error(string code, string description)
        {
            return new IdentityError
            {
                Code = code,
                Description = description
            };
        }

        public override IdentityError DefaultError() => Error(nameof(DefaultError), "Сталася невідома помилка.");
        public override IdentityError ConcurrencyFailure() => Error(nameof(ConcurrencyFailure), "Дані було змінено. Повторіть операцію.");
        public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "Неправильний пароль.");
        public override IdentityError InvalidToken() => Error(nameof(InvalidToken), "Недійсний токен.");
        public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), "Некоректна електронна пошта.");
        public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), "Користувач із такою електронною поштою вже існує.");
        public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), "Некоректне ім’я користувача.");
        public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), "Користувач із таким ім’ям вже існує.");
        public override IdentityError InvalidRoleName(string? role) => Error(nameof(InvalidRoleName), "Некоректна назва ролі.");
        public override IdentityError DuplicateRoleName(string role) => Error(nameof(DuplicateRoleName), "Така роль вже існує.");
        public override IdentityError UserAlreadyInRole(string role) => Error(nameof(UserAlreadyInRole), "Користувач вже має цю роль.");
        public override IdentityError UserNotInRole(string role) => Error(nameof(UserNotInRole), "Користувач не має цієї ролі.");
        public override IdentityError UserAlreadyHasPassword() => Error(nameof(UserAlreadyHasPassword), "Користувач вже має пароль.");
        public override IdentityError UserLockoutNotEnabled() => Error(nameof(UserLockoutNotEnabled), "Тимчасове блокування входу не ввімкнено.");
        public override IdentityError LoginAlreadyAssociated() => Error(nameof(LoginAlreadyAssociated), "Цей спосіб входу вже використовується.");
        public override IdentityError RecoveryCodeRedemptionFailed() => Error(nameof(RecoveryCodeRedemptionFailed), "Недійсний код відновлення.");
        public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"Пароль повинен містити щонайменше {length} символів.");
        public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "Пароль повинен містити щонайменше одну цифру.");
        public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), "Пароль повинен містити малу літеру.");
        public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), "Пароль повинен містити велику літеру.");
        public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), "Пароль повинен містити спеціальний символ.");
        public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Error(nameof(PasswordRequiresUniqueChars), $"Пароль повинен містити щонайменше {uniqueChars} різних символів.");
    }
}