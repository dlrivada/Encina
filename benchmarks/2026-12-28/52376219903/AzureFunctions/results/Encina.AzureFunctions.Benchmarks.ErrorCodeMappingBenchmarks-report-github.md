```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.05 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     |  8.396 ns | 0.0415 ns | 0.0388 ns |  8.384 ns |  1.27 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     |  9.552 ns | 0.0490 ns | 0.0383 ns |  9.545 ns |  1.44 |    0.01 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  7.129 ns | 0.0465 ns | 0.0413 ns |  7.129 ns |  1.08 |    0.01 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     |  8.469 ns | 0.0376 ns | 0.0333 ns |  8.469 ns |  1.28 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 26.955 ns | 0.2963 ns | 0.2474 ns | 26.974 ns |  4.07 |    0.04 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 34.019 ns | 0.4401 ns | 0.4116 ns | 34.004 ns |  5.14 |    0.07 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  6.615 ns | 0.0536 ns | 0.0448 ns |  6.599 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  6.469 ns | 0.1234 ns | 0.1561 ns |  6.370 ns |  0.98 |    0.02 |         - |          NA |
|                                 |            |                |             |             |           |           |           |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           |  8.360 ns | 0.8003 ns | 0.0439 ns |  8.346 ns |  1.38 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           |  9.534 ns | 0.1975 ns | 0.0108 ns |  9.535 ns |  1.58 |    0.00 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           |  7.085 ns | 0.2406 ns | 0.0132 ns |  7.090 ns |  1.17 |    0.00 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           |  8.493 ns | 0.9171 ns | 0.0503 ns |  8.507 ns |  1.40 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 30.424 ns | 3.9652 ns | 0.2173 ns | 30.469 ns |  5.03 |    0.03 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 35.326 ns | 2.6418 ns | 0.1448 ns | 35.355 ns |  5.84 |    0.03 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  6.049 ns | 0.3220 ns | 0.0176 ns |  6.047 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  6.549 ns | 1.0584 ns | 0.0580 ns |  6.522 ns |  1.08 |    0.01 |         - |          NA |
