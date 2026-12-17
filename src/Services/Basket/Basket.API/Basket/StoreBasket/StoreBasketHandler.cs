using Basket.API.Data;
using Discount.Grpc;

namespace Basket.API.Basket.StoreBasket
{
    public record StoreBasketCommand(ShoppingCart Cart) : ICommand<StoreBasketResult>;

    public record StoreBasketResult(string UserName);

    public class StoreBasketCommandValidator : AbstractValidator<StoreBasketCommand>
    {
        public StoreBasketCommandValidator()
        {
            RuleFor(x => x.Cart).NotNull().WithMessage("Shopping cart cannot be null.");
            RuleFor(x => x.Cart.UserName).NotEmpty().WithMessage("User name cannot be empty.");
            RuleFor(x => x.Cart.Items).NotEmpty().WithMessage("Shopping cart must contain at least one item.");
        }
    }


    public class StoreBasketCommandHandler
        (IBasketRepository repository, DiscountProtoService.DiscountProtoServiceClient discountClient)
        : ICommandHandler<StoreBasketCommand, StoreBasketResult>
    {
        public async Task<StoreBasketResult> Handle(StoreBasketCommand command, CancellationToken cancellationToken)
        {

            var cart = command.Cart;

            await DeductDiscountsFromCartItems(cart, cancellationToken);
            await repository.UpdateBasketAsync(cart, cancellationToken);

            return new StoreBasketResult(cart.UserName);

        }


        private async Task DeductDiscountsFromCartItems(ShoppingCart cart, CancellationToken cancellationToken)
        {
            foreach (var item in cart.Items)
            {
                var discountRequest = new GetDiscountRequest { ProductName = item.ProductName };
                var discountResponse = await discountClient.GetDiscountAsync(discountRequest, cancellationToken: cancellationToken);
                if (discountResponse != null)
                {
                    item.Price -= discountResponse.Amount;
                }
            }
        }
    }
}
