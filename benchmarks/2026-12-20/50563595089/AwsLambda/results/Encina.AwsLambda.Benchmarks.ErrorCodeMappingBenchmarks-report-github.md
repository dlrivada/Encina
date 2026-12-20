```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.69 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |---------:|---------:|---------:|---------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 15.32 ns | 0.056 ns | 0.046 ns | 15.30 ns |  1.39 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 17.19 ns | 0.025 ns | 0.023 ns | 17.19 ns |  1.56 |    0.01 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     | 12.54 ns | 0.050 ns | 0.047 ns | 12.52 ns |  1.14 |    0.01 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     | 13.77 ns | 0.075 ns | 0.066 ns | 13.74 ns |  1.25 |    0.01 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 15.29 ns | 0.023 ns | 0.018 ns | 15.28 ns |  1.39 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 52.09 ns | 0.250 ns | 0.234 ns | 52.24 ns |  4.74 |    0.03 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 65.45 ns | 0.780 ns | 0.691 ns | 65.22 ns |  5.95 |    0.07 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     | 11.00 ns | 0.058 ns | 0.055 ns | 10.98 ns |  1.00 |    0.00 |         - |          NA |
|                                 |            |                |             |             |          |          |          |          |       |         |           |             |
| MapAuthorizationUnauthenticated | MediumRun  | 15             | 2           | 10          | 15.39 ns | 0.099 ns | 0.142 ns | 15.33 ns |  1.40 |    0.02 |         - |          NA |
| MapAuthorizationForbidden       | MediumRun  | 15             | 2           | 10          | 17.34 ns | 0.120 ns | 0.168 ns | 17.26 ns |  1.58 |    0.02 |         - |          NA |
| MapNotFoundError                | MediumRun  | 15             | 2           | 10          | 12.55 ns | 0.035 ns | 0.051 ns | 12.52 ns |  1.14 |    0.01 |         - |          NA |
| MapConflictError                | MediumRun  | 15             | 2           | 10          | 13.63 ns | 0.122 ns | 0.175 ns | 13.64 ns |  1.24 |    0.02 |         - |          NA |
| MapUnknownError                 | MediumRun  | 15             | 2           | 10          | 15.18 ns | 0.101 ns | 0.142 ns | 15.27 ns |  1.38 |    0.02 |         - |          NA |
| MapMultipleValidationErrors     | MediumRun  | 15             | 2           | 10          | 52.35 ns | 0.209 ns | 0.313 ns | 52.43 ns |  4.76 |    0.04 |         - |          NA |
| MapMixedErrors                  | MediumRun  | 15             | 2           | 10          | 65.33 ns | 0.257 ns | 0.361 ns | 65.44 ns |  5.94 |    0.05 |         - |          NA |
| MapValidationError              | MediumRun  | 15             | 2           | 10          | 10.99 ns | 0.045 ns | 0.067 ns | 10.97 ns |  1.00 |    0.00 |         - |          NA |
