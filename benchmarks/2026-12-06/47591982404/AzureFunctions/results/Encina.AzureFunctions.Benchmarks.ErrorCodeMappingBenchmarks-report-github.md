```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 15.38 ns | 0.122 ns | 0.114 ns |  1.40 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 17.56 ns | 0.080 ns | 0.067 ns |  1.60 |    0.01 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     | 13.46 ns | 0.044 ns | 0.039 ns |  1.23 |    0.00 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 15.05 ns | 0.103 ns | 0.096 ns |  1.37 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 52.51 ns | 0.194 ns | 0.162 ns |  4.79 |    0.02 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 65.92 ns | 0.481 ns | 0.450 ns |  6.02 |    0.04 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     | 10.96 ns | 0.020 ns | 0.017 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     | 12.51 ns | 0.009 ns | 0.008 ns |  1.14 |    0.00 |         - |          NA |
|                                 |            |                |             |             |          |          |          |       |         |           |             |
| MapAuthorizationUnauthenticated | MediumRun  | 15             | 2           | 10          | 15.32 ns | 0.023 ns | 0.029 ns |  1.40 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | MediumRun  | 15             | 2           | 10          | 17.41 ns | 0.127 ns | 0.182 ns |  1.59 |    0.02 |         - |          NA |
| MapConflictError                | MediumRun  | 15             | 2           | 10          | 13.66 ns | 0.118 ns | 0.169 ns |  1.24 |    0.02 |         - |          NA |
| MapUnknownError                 | MediumRun  | 15             | 2           | 10          | 15.17 ns | 0.123 ns | 0.168 ns |  1.38 |    0.02 |         - |          NA |
| MapMultipleValidationErrors     | MediumRun  | 15             | 2           | 10          | 52.26 ns | 0.306 ns | 0.419 ns |  4.76 |    0.04 |         - |          NA |
| MapMixedErrors                  | MediumRun  | 15             | 2           | 10          | 65.42 ns | 0.384 ns | 0.550 ns |  5.96 |    0.06 |         - |          NA |
| MapValidationError              | MediumRun  | 15             | 2           | 10          | 10.98 ns | 0.038 ns | 0.057 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | MediumRun  | 15             | 2           | 10          | 12.54 ns | 0.046 ns | 0.067 ns |  1.14 |    0.01 |         - |          NA |
