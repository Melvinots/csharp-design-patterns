using System.Globalization;
using ChainOfResponsibility.Handlers;
using ChainOfResponsibility.Refunds;
using Shared;

DemoConsole.Title("Chain of Responsibility Pattern: Who Approves a Refund?");

// Read from top to bottom: this is the order in which a request is passed on.
var fullChain =
    new FraudCheck(
        new AutomaticApproval(
            new StaffApproval("Team lead", limit: 5_000m,
                new StaffApproval("Manager", limit: 50_000m))));

DemoConsole.Section("Fraud check > automatic > team lead > manager");

ShowDecisions(fullChain,
    new RefundRequest(1001, 300m, daysSincePurchase: 5, earlierRefunds: 0),
    new RefundRequest(1002, 300m, daysSincePurchase: 60, earlierRefunds: 0),
    new RefundRequest(1003, 20_000m, daysSincePurchase: 5, earlierRefunds: 0),
    new RefundRequest(1004, 90_000m, daysSincePurchase: 5, earlierRefunds: 0),
    new RefundRequest(1005, 300m, daysSincePurchase: 5, earlierRefunds: 7));

// Another chain from the same classes. No handler was changed.
var holidayChain =
    new FraudCheck(
        new StaffApproval("Manager", limit: 50_000m));

DemoConsole.Section("On holidays: fraud check > manager");

ShowDecisions(holidayChain,
    new RefundRequest(1001, 300m, daysSincePurchase: 5, earlierRefunds: 0));

DemoConsole.WaitForExit();

static void ShowDecisions(RefundHandler chain, params RefundRequest[] requests) =>
    DemoConsole.Table(
        ["Order", "Amount", "Days", "Outcome", "Reason"],
        requests.Select(request =>
        {
            // The caller only knows the first link.
            var decision = chain.Handle(request);

            return new[]
            {
                request.OrderId.ToString(CultureInfo.InvariantCulture),
                request.Amount.ToString("F2", CultureInfo.InvariantCulture),
                request.DaysSincePurchase.ToString(CultureInfo.InvariantCulture),
                decision.Outcome.ToString(),
                decision.Reason
            };
        }));
