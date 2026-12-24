using AILZ80ASM.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AILZ80ASM.Assembler
{
    public static class AsmException
    {
        public static Exception ConvertException(Error.ErrorCodeEnum errorCode, string target, Exception exception)
        {
            return exception switch
            {
                ErrorAssembleException => exception,
                ErrorLineItemException => exception,
                InvalidAIValueException ex => new ErrorAssembleException(Error.ErrorCodeEnum.E0004, ex.Message),
                InvalidAIMathException ex => new ErrorAssembleException(Error.ErrorCodeEnum.E0004, ex.Message),
                InvalidAIValueLabelOperatorException ex => new ErrorAssembleException(Error.ErrorCodeEnum.E0026, ex.Message),
                InvalidAIValueLabelAmbiguousException ex => ex.LabelTypeEnum == InvalidAIValueLabelAmbiguousException.LabelType.Normal
                    ? new ErrorAssembleException(Error.ErrorCodeEnum.E0008, ex.Message)
                    : new ErrorAssembleException(Error.ErrorCodeEnum.E0012),
                CharMapNotFoundException ex => new ErrorAssembleException(Error.ErrorCodeEnum.E2106, ex.Message),
                CharMapConvertException ex => new ErrorAssembleException(Error.ErrorCodeEnum.E2105, ex.Message),
                InvalidAIStringEscapeSequenceException ex => new ErrorAssembleException(Error.ErrorCodeEnum.E0005, ex.Value),
                CircularReferenceException ex => new ErrorAssembleException(Error.ErrorCodeEnum.E0007, ex.Message),
                DivideByZeroException => new ErrorAssembleException(Error.ErrorCodeEnum.E0006, target),
                OutputAddressUsageException => new ErrorAssembleException(Error.ErrorCodeEnum.E0010),
                UnresolvedProgramAddressException ex => new ErrorAssembleException(Error.ErrorCodeEnum.E0011, ex, ex.Message),
                _ => new ErrorAssembleException(errorCode, $"演算対象:{target}"),
            };
        }

        public static T TryCatch<T>(Error.ErrorCodeEnum errorCode, string target, Func<T> func)
        {
            try
            {
                return func.Invoke();
            }
            catch (ErrorAssembleException)
            {
                throw;
            }
            catch (ErrorLineItemException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw ConvertException(errorCode, target, ex);
            }
        }
    }
}
