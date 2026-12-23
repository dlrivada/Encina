```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.74GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 11.626 ns |  0.2288 ns | 0.2028 ns |  1.44 |    0.04 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 12.836 ns |  0.2517 ns | 0.3091 ns |  1.59 |    0.05 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  9.036 ns |  0.1673 ns | 0.1927 ns |  1.12 |    0.03 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 10.835 ns |  0.1483 ns | 0.1387 ns |  1.34 |    0.03 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 37.365 ns |  0.7233 ns | 0.9655 ns |  4.63 |    0.15 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 45.806 ns |  0.9104 ns | 1.1838 ns |  5.68 |    0.18 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  8.065 ns |  0.1583 ns | 0.1693 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  8.801 ns |  0.1684 ns | 0.1802 ns |  1.09 |    0.03 |         - |          NA |
|                                 |            |                |             |             |           |            |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           | 11.705 ns |  3.7614 ns | 0.2062 ns |  1.39 |    0.04 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           | 12.848 ns |  3.7614 ns | 0.2062 ns |  1.53 |    0.05 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           | 10.223 ns |  4.0697 ns | 0.2231 ns |  1.21 |    0.04 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           | 11.449 ns |  1.5998 ns | 0.0877 ns |  1.36 |    0.04 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 39.868 ns | 12.1817 ns | 0.6677 ns |  4.74 |    0.14 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 44.810 ns |  5.1916 ns | 0.2846 ns |  5.32 |    0.14 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  8.424 ns |  4.6934 ns | 0.2573 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  9.147 ns |  1.2640 ns | 0.0693 ns |  1.09 |    0.03 |         - |          NA |
