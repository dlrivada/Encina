```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.48GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.77 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     |  8.226 ns |  0.1211 ns | 0.0945 ns |  1.45 |    0.02 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     |  9.173 ns |  0.0862 ns | 0.0764 ns |  1.62 |    0.02 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  6.608 ns |  0.1296 ns | 0.1492 ns |  1.17 |    0.03 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  6.893 ns |  0.1329 ns | 0.1907 ns |  1.22 |    0.04 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     |  8.200 ns |  0.0488 ns | 0.0432 ns |  1.45 |    0.02 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 27.297 ns |  0.4683 ns | 0.4151 ns |  4.82 |    0.08 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 34.751 ns |  0.6270 ns | 0.9384 ns |  6.14 |    0.17 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  5.663 ns |  0.0683 ns | 0.0570 ns |  1.00 |    0.00 |         - |          NA |
|                                 |            |                |             |             |           |            |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           |  8.042 ns |  0.9010 ns | 0.0494 ns |  1.43 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           |  9.548 ns |  1.0358 ns | 0.0568 ns |  1.69 |    0.01 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  6.319 ns |  1.0829 ns | 0.0594 ns |  1.12 |    0.01 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           |  6.807 ns |  0.3350 ns | 0.0184 ns |  1.21 |    0.00 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           |  8.728 ns |  7.6482 ns | 0.4192 ns |  1.55 |    0.06 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 27.019 ns |  7.9084 ns | 0.4335 ns |  4.79 |    0.07 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 35.351 ns | 12.1655 ns | 0.6668 ns |  6.27 |    0.10 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  5.640 ns |  0.2934 ns | 0.0161 ns |  1.00 |    0.00 |         - |          NA |
