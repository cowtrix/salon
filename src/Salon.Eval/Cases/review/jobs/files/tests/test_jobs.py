from src.jobs import Jobs


def test_new_jobs_are_empty():
    assert Jobs().is_empty()


def test_a_waiting_job_is_not_empty():
    jobs = Jobs()
    jobs.push("a")
    assert not jobs.is_empty()
