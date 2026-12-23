```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     |  8.503 ns |  0.0609 ns | 0.0508 ns |  1.42 |    0.02 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     |  9.954 ns |  0.1936 ns | 0.1617 ns |  1.67 |    0.03 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  6.766 ns |  0.1251 ns | 0.1171 ns |  1.13 |    0.02 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  7.213 ns |  0.1428 ns | 0.1335 ns |  1.21 |    0.03 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     |  8.188 ns |  0.0835 ns | 0.0740 ns |  1.37 |    0.02 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 27.536 ns |  0.5436 ns | 0.5583 ns |  4.61 |    0.11 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 35.092 ns |  0.5467 ns | 0.5114 ns |  5.88 |    0.11 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  5.970 ns |  0.0914 ns | 0.0810 ns |  1.00 |    0.00 |         - |          NA |
|                                 |            |                |             |             |           |            |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           |  8.628 ns |  4.0853 ns | 0.2239 ns |  1.40 |    0.09 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           |  9.860 ns |  6.1721 ns | 0.3383 ns |  1.60 |    0.10 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  6.707 ns |  3.0497 ns | 0.1672 ns |  1.09 |    0.07 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           |  7.221 ns |  2.4520 ns | 0.1344 ns |  1.17 |    0.07 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           |  8.509 ns |  4.2624 ns | 0.2336 ns |  1.38 |    0.09 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 29.711 ns | 22.6154 ns | 1.2396 ns |  4.81 |    0.33 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 35.819 ns |  3.1139 ns | 0.1707 ns |  5.80 |    0.34 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  6.197 ns |  7.8957 ns | 0.4328 ns |  1.00 |    0.00 |         - |          NA |
