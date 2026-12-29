```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.48GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     |  8.094 ns |  0.1527 ns | 0.1354 ns |  1.41 |    0.03 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     |  9.398 ns |  0.1854 ns | 0.1643 ns |  1.63 |    0.04 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  6.495 ns |  0.1246 ns | 0.1484 ns |  1.13 |    0.03 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  6.940 ns |  0.1348 ns | 0.1195 ns |  1.21 |    0.03 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     |  7.904 ns |  0.1506 ns | 0.1611 ns |  1.37 |    0.04 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 26.984 ns |  0.4156 ns | 0.3888 ns |  4.69 |    0.11 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 34.715 ns |  0.6814 ns | 0.8112 ns |  6.04 |    0.17 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  5.750 ns |  0.1136 ns | 0.1062 ns |  1.00 |    0.00 |         - |          NA |
|                                 |            |                |             |             |           |            |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           |  7.898 ns |  1.4870 ns | 0.0815 ns |  1.38 |    0.04 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           | 13.129 ns |  6.8358 ns | 0.3747 ns |  2.29 |    0.09 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  6.298 ns |  0.3712 ns | 0.0203 ns |  1.10 |    0.03 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           |  6.785 ns |  1.7350 ns | 0.0951 ns |  1.18 |    0.04 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           |  7.990 ns |  4.4848 ns | 0.2458 ns |  1.39 |    0.06 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 26.812 ns | 10.7250 ns | 0.5879 ns |  4.67 |    0.16 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 33.180 ns |  2.2284 ns | 0.1221 ns |  5.78 |    0.17 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  5.748 ns |  3.6174 ns | 0.1983 ns |  1.00 |    0.00 |         - |          NA |
