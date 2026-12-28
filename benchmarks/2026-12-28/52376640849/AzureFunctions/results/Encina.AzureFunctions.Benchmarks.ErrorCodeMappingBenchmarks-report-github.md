```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     |  8.294 ns | 0.0351 ns | 0.0312 ns |  1.15 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     |  9.661 ns | 0.0568 ns | 0.0474 ns |  1.34 |    0.01 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  7.040 ns | 0.0588 ns | 0.0491 ns |  0.98 |    0.01 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     |  8.078 ns | 0.0719 ns | 0.0601 ns |  1.12 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 27.279 ns | 0.3753 ns | 0.3326 ns |  3.78 |    0.05 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 35.269 ns | 0.3411 ns | 0.3024 ns |  4.89 |    0.05 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  7.213 ns | 0.0401 ns | 0.0355 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  6.892 ns | 0.1378 ns | 0.1587 ns |  0.96 |    0.02 |         - |          NA |
|                                 |            |                |             |             |           |           |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           |  9.056 ns | 1.2970 ns | 0.0711 ns |  1.52 |    0.03 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           |  9.603 ns | 0.2065 ns | 0.0113 ns |  1.61 |    0.03 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           |  6.889 ns | 0.1652 ns | 0.0091 ns |  1.15 |    0.02 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           |  8.049 ns | 1.9096 ns | 0.1047 ns |  1.35 |    0.03 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 26.710 ns | 0.9627 ns | 0.0528 ns |  4.48 |    0.08 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 34.541 ns | 6.1174 ns | 0.3353 ns |  5.79 |    0.12 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  5.966 ns | 2.3332 ns | 0.1279 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  7.016 ns | 2.5739 ns | 0.1411 ns |  1.18 |    0.03 |         - |          NA |
