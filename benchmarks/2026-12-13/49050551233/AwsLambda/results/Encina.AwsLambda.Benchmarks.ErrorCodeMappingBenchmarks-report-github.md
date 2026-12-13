```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.76GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.75 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |---------:|---------:|---------:|---------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 18.07 ns | 0.027 ns | 0.022 ns | 18.06 ns |  1.50 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 20.20 ns | 0.112 ns | 0.099 ns | 20.16 ns |  1.68 |    0.01 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     | 12.99 ns | 0.065 ns | 0.061 ns | 12.97 ns |  1.08 |    0.01 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     | 13.75 ns | 0.048 ns | 0.045 ns | 13.73 ns |  1.14 |    0.01 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 15.55 ns | 0.130 ns | 0.121 ns | 15.50 ns |  1.29 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 60.70 ns | 0.474 ns | 0.443 ns | 60.48 ns |  5.04 |    0.04 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 71.06 ns | 0.381 ns | 0.357 ns | 70.95 ns |  5.90 |    0.04 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     | 12.04 ns | 0.053 ns | 0.047 ns | 12.03 ns |  1.00 |    0.00 |         - |          NA |
|                                 |            |                |             |             |          |          |          |          |       |         |           |             |
| MapAuthorizationUnauthenticated | MediumRun  | 15             | 2           | 10          | 18.75 ns | 0.249 ns | 0.350 ns | 18.98 ns |  1.51 |    0.03 |         - |          NA |
| MapAuthorizationForbidden       | MediumRun  | 15             | 2           | 10          | 20.59 ns | 0.130 ns | 0.195 ns | 20.67 ns |  1.65 |    0.02 |         - |          NA |
| MapNotFoundError                | MediumRun  | 15             | 2           | 10          | 13.51 ns | 0.070 ns | 0.103 ns | 13.46 ns |  1.09 |    0.01 |         - |          NA |
| MapConflictError                | MediumRun  | 15             | 2           | 10          | 13.97 ns | 0.105 ns | 0.154 ns | 13.95 ns |  1.12 |    0.01 |         - |          NA |
| MapUnknownError                 | MediumRun  | 15             | 2           | 10          | 15.99 ns | 0.109 ns | 0.157 ns | 15.94 ns |  1.28 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | MediumRun  | 15             | 2           | 10          | 59.97 ns | 0.256 ns | 0.376 ns | 59.80 ns |  4.82 |    0.04 |         - |          NA |
| MapMixedErrors                  | MediumRun  | 15             | 2           | 10          | 68.39 ns | 0.205 ns | 0.294 ns | 68.35 ns |  5.49 |    0.04 |         - |          NA |
| MapValidationError              | MediumRun  | 15             | 2           | 10          | 12.45 ns | 0.054 ns | 0.080 ns | 12.46 ns |  1.00 |    0.00 |         - |          NA |
