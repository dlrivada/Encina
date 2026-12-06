```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.08 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |---------:|---------:|---------:|---------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 15.37 ns | 0.110 ns | 0.097 ns | 15.34 ns |  1.40 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 17.58 ns | 0.112 ns | 0.105 ns | 17.52 ns |  1.60 |    0.01 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     | 12.50 ns | 0.020 ns | 0.015 ns | 12.49 ns |  1.14 |    0.00 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     | 13.47 ns | 0.056 ns | 0.052 ns | 13.44 ns |  1.23 |    0.01 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 15.05 ns | 0.103 ns | 0.096 ns | 15.00 ns |  1.37 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 52.59 ns | 0.244 ns | 0.216 ns | 52.47 ns |  4.79 |    0.02 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 65.76 ns | 0.379 ns | 0.354 ns | 65.56 ns |  6.00 |    0.03 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     | 10.97 ns | 0.036 ns | 0.030 ns | 10.96 ns |  1.00 |    0.00 |         - |          NA |
|                                 |            |                |             |             |          |          |          |          |       |         |           |             |
| MapAuthorizationUnauthenticated | MediumRun  | 15             | 2           | 10          | 15.32 ns | 0.020 ns | 0.028 ns | 15.32 ns |  1.40 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | MediumRun  | 15             | 2           | 10          | 17.37 ns | 0.112 ns | 0.157 ns | 17.41 ns |  1.58 |    0.02 |         - |          NA |
| MapNotFoundError                | MediumRun  | 15             | 2           | 10          | 12.59 ns | 0.065 ns | 0.096 ns | 12.58 ns |  1.15 |    0.01 |         - |          NA |
| MapConflictError                | MediumRun  | 15             | 2           | 10          | 13.64 ns | 0.137 ns | 0.192 ns | 13.75 ns |  1.24 |    0.02 |         - |          NA |
| MapUnknownError                 | MediumRun  | 15             | 2           | 10          | 15.16 ns | 0.135 ns | 0.176 ns | 15.15 ns |  1.38 |    0.02 |         - |          NA |
| MapMultipleValidationErrors     | MediumRun  | 15             | 2           | 10          | 52.35 ns | 0.303 ns | 0.434 ns | 52.36 ns |  4.77 |    0.05 |         - |          NA |
| MapMixedErrors                  | MediumRun  | 15             | 2           | 10          | 65.53 ns | 0.343 ns | 0.513 ns | 65.57 ns |  5.97 |    0.06 |         - |          NA |
| MapValidationError              | MediumRun  | 15             | 2           | 10          | 10.98 ns | 0.045 ns | 0.062 ns | 10.96 ns |  1.00 |    0.00 |         - |          NA |
