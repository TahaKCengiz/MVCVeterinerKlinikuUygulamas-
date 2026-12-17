using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PetVet.Models;

// Türkçe giriş: 1250,50 veya 1.250,50. Nokta yalnızca üçlü grup ayırıcıdır.
public sealed class TurkceOndalikBinder : IModelBinder
{
    private static readonly Regex Bicim = new(@"^[+-]?(?:[0-9]+|[0-9]{1,3}(?:\.[0-9]{3})+)(?:,[0-9]+)?$", RegexOptions.CultureInvariant);
    public Task BindModelAsync(ModelBindingContext context)
    {
        var value = context.ValueProvider.GetValue(context.ModelName);
        if (value == ValueProviderResult.None)
        {
            context.ModelState.TryAddModelError(context.ModelName, "Bu alan zorunludur.");
            return Task.CompletedTask;
        }
        context.ModelState.SetModelValue(context.ModelName, value);
        var text = value.FirstValue?.Trim() ?? "";
        if (Bicim.IsMatch(text) && decimal.TryParse(text, NumberStyles.Number,
                CultureInfo.GetCultureInfo("tr-TR"), out var number))
            context.Result = ModelBindingResult.Success(number);
        else
            context.ModelState.TryAddModelError(context.ModelName, "Türkçe sayı biçiminde geçerli bir değer girin (ör. 1.250,50).");
        return Task.CompletedTask;
    }
}
