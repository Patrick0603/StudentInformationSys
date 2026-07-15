using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models.Attributes
{
    public class RequiredIfAttribute : ValidationAttribute
    {
        private readonly string _propertyName;
        private readonly object _desiredValue;

        public RequiredIfAttribute(string propertyName, object desiredValue, string errorMessage = "")
        {
            _propertyName = propertyName;
            _desiredValue = desiredValue;
            ErrorMessage = errorMessage;
        }

        protected override ValidationResult IsValid(object? value, ValidationContext validationContext)
        {
            var instance = validationContext.ObjectInstance;
            var property = instance.GetType().GetProperty(_propertyName);

            if (property == null)
            {
                return new ValidationResult($"Unknown property: {_propertyName}");
            }

            var propertyValue = property.GetValue(instance);

            if (propertyValue != null && propertyValue.Equals(_desiredValue))
            {
                if (value == null || (value is string str && string.IsNullOrWhiteSpace(str)))
                {
                    return new ValidationResult(ErrorMessage);
                }
            }

            return ValidationResult.Success!;
        }
    }
}