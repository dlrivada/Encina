```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.76 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 18.74 ns | 0.025 ns | 0.021 ns |  1.56 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 20.11 ns | 0.060 ns | 0.050 ns |  1.68 |    0.01 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     | 13.35 ns | 0.038 ns | 0.035 ns |  1.12 |    0.00 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 15.57 ns | 0.082 ns | 0.077 ns |  1.30 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 60.59 ns | 0.234 ns | 0.219 ns |  5.06 |    0.02 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 71.49 ns | 0.330 ns | 0.276 ns |  5.97 |    0.03 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     | 11.98 ns | 0.045 ns | 0.042 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     | 13.08 ns | 0.017 ns | 0.013 ns |  1.09 |    0.00 |         - |          NA |
|                                 |            |                |             |             |          |          |          |       |         |           |             |
| MapAuthorizationUnauthenticated | MediumRun  | 15             | 2           | 10          | 18.98 ns | 0.104 ns | 0.143 ns |  1.54 |    0.02 |         - |          NA |
| MapAuthorizationForbidden       | MediumRun  | 15             | 2           | 10          | 20.73 ns | 0.105 ns | 0.158 ns |  1.68 |    0.02 |         - |          NA |
| MapConflictError                | MediumRun  | 15             | 2           | 10          | 13.92 ns | 0.115 ns | 0.169 ns |  1.13 |    0.02 |         - |          NA |
| MapUnknownError                 | MediumRun  | 15             | 2           | 10          | 16.07 ns | 0.064 ns | 0.094 ns |  1.31 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | MediumRun  | 15             | 2           | 10          | 59.62 ns | 0.189 ns | 0.277 ns |  4.85 |    0.04 |         - |          NA |
| MapMixedErrors                  | MediumRun  | 15             | 2           | 10          | 68.32 ns | 0.213 ns | 0.313 ns |  5.55 |    0.05 |         - |          NA |
| MapValidationError              | MediumRun  | 15             | 2           | 10          | 12.30 ns | 0.064 ns | 0.095 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | MediumRun  | 15             | 2           | 10          | 13.31 ns | 0.132 ns | 0.189 ns |  1.08 |    0.02 |         - |          NA |
