from src import rates


def cost(service, kilograms):
    """What it costs to send a parcel, in pence."""
    if service == "standard":
        return rates.STANDARD * kilograms
    raise ValueError(f"unknown service: {service}")
