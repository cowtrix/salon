# Tavily's search API

Read on 24 December 2026 from Tavily's own pages, by an agent, for SAL-PL-78a. No request was sent.
What a page did not say is marked "not stated". Sources:

- https://docs.tavily.com/documentation/api-reference/endpoint/search.md (an OpenAPI description)
- https://docs.tavily.com/documentation/api-credits
- https://docs.tavily.com/documentation/rate-limits
- https://help.tavily.com/articles/1612400809-storing-caching-retaining-output

## Request

`POST https://api.tavily.com/search`, with a JSON body (`application/json`).

The key goes in a bearer authentication header, "in the form Bearer <token>, where <token> is your
Tavily API key (e.g., Bearer tvly-YOUR_API_KEY)". The scheme is `http` `bearer`, so the header is
`Authorization: Bearer tvly-…`. The page does not write the header's name.

Only `query` is required. The fields that bear on a plain search:

| Field | Type and default | What it does |
|---|---|---|
| `query` | string, required | The search. A limit on its length is not stated. |
| `search_depth` | `basic` (default), `advanced`, `fast`, `ultra-fast` | `basic` is balanced. `advanced` is slower and costs twice as much. |
| `max_results` | integer, default 10, 0 to 20 | The most results. |
| `topic` | `general` (default), `news`, `finance` | |
| `time_range` | `day`, `week`, `month`, `year` or `d`, `w`, `m`, `y`; default null | Filters by date of publication. |
| `start_date`, `end_date` | `YYYY-MM-DD`, default null | |
| `include_answer` | false (default), true, `basic`, `advanced` | An answer written by a model. |
| `include_raw_content` | false (default), true, `markdown`, `text` | The page's text with each result. |
| `include_images`, `include_favicon` | false by default | |
| `include_domains` | list, default empty, at most 300 | `include_domains_mode` is `restrict` (default) or `prefer`; set without `include_domains` it gives a 400. |
| `exclude_domains` | list, default empty, at most 150 | |
| `max_age_hours` | integer, -1 to 720, default null | How old a copy kept by Tavily may be. Can give a 434 on plans that do not pay. |
| `include_usage` | false by default | Adds the credits used to the answer. |
| `auto_parameters` | false by default | Lets Tavily choose the settings. It may choose `advanced`, and costs 2 credits. |

Others, not needed here: `chunks_per_source`, `include_published_date`, `filter_by_published_date`,
`include_image_descriptions`, `country`, `language`, `filter_by_language`, `exact_match`, `safe_search`.

## Answer

Status 200, a JSON object. `query`, `answer`, `images`, `results` and `response_time` are listed as
required, though `answer` is described as given only where it was asked for: read it as one that may
be null or missing.

- `results`: a list, the most relevant first. Each has `title` (string), `url` (string), `content`
  (string, a short extract of the page), `score` (number) and `id` (string). `raw_content`,
  `published_date`, `favicon` and `images` come where they are asked for, and may be null.
- `response_time`: declared a number of seconds, while the page's example is the string `'1.67'`.
  A client should take either, or not read it.
- `usage`: such as `{"credits": 1}`. `request_id`: a string, for asking Tavily's support.

The page gives an example for each field and none of a whole answer. This one is put together from
those, and was not received from Tavily:

```json
{
  "query": "Who is Leo Messi?",
  "answer": null,
  "images": [],
  "results": [
    {
      "id": "a3f9c2-04",
      "title": "Lionel Messi Facts | Britannica",
      "url": "https://www.britannica.com/facts/Lionel-Messi",
      "content": "Lionel Messi, an Argentine footballer, is widely regarded ...",
      "score": 0.81025416,
      "raw_content": null
    }
  ],
  "response_time": "1.67",
  "request_id": "123e4567-e89b-12d3-a456-426614174111"
}
```

## Errors

| Status | Meaning | `detail` |
|---|---|---|
| 400 | The request is invalid | `{"error": "…"}` |
| 401 | The key is wrong or missing | `{"error": "Unauthorized: missing or invalid API key."}` |
| 422 | A field failed validation | a list: `[{"type": "string_type", "loc": ["body", "query"], "msg": "Input should be a valid string", "input": []}]` |
| 429 | Too many requests | `{"error": "Your request has been blocked due to excessive requests. …"}`, with a `Retry-After` header in whole seconds |
| 432 | The key's or the plan's limit is used up | a message |
| 433 | The pay-as-you-go limit is used up | a message |
| 434 | Live fetching is not to be had on this plan just now | a message |
| 500 | A fault at Tavily | `{"error": "Internal Server Error"}` |

`detail` is an object for some and a list for 422. Tavily says to go by the status and the header,
"rather than matching the message text".

## Cost and limits

- `basic`, `fast` and `ultra-fast` cost 1 credit a request, `advanced` 2. What `include_answer` and
  `include_raw_content` add is not stated.
- 1,000 credits a month are free, with no payment card. After that 0.008 dollars a credit, or less
  on a monthly plan.
- 100 requests a minute on the free plan and 1,000 with pay-as-you-go. All keys of an account share
  the limit.

## Keeping what comes back

From Tavily's help page, which describes its terms. The terms themselves were not read.

- "You may store search result metadata, snippets, full page content, and complete API responses,
  including long-term."
- "Tavily's Terms do not set a maximum retention period, or require you to delete results you've
  stored." This holds after a subscription ends.
- The content of a page still belongs to its publisher. An answer written by Tavily's model has
  conditions of its own, so it is simplest not to ask for one.
