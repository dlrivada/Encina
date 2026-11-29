```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.01GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 14.89 ns | 0.083 ns | 0.074 ns |  1.40 |    0.02 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 15.61 ns | 0.086 ns | 0.081 ns |  1.47 |    0.02 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     | 11.78 ns | 0.148 ns | 0.138 ns |  1.11 |    0.02 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     | 13.19 ns | 0.103 ns | 0.096 ns |  1.24 |    0.02 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 13.52 ns | 0.160 ns | 0.150 ns |  1.27 |    0.02 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 54.88 ns | 0.296 ns | 0.277 ns |  5.16 |    0.08 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 68.14 ns | 1.142 ns | 1.068 ns |  6.40 |    0.13 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     | 10.64 ns | 0.178 ns | 0.157 ns |  1.00 |    0.02 |         - |          NA |
|                                 |            |                |             |             |          |          |          |       |         |           |             |
| MapAuthorizationUnauthenticated | MediumRun  | 15             | 2           | 10          | 13.66 ns | 0.054 ns | 0.080 ns |  1.34 |    0.03 |         - |          NA |
| MapAuthorizationForbidden       | MediumRun  | 15             | 2           | 10          | 15.65 ns | 0.051 ns | 0.075 ns |  1.53 |    0.03 |         - |          NA |
| MapNotFoundError                | MediumRun  | 15             | 2           | 10          | 11.95 ns | 0.106 ns | 0.158 ns |  1.17 |    0.03 |         - |          NA |
| MapConflictError                | MediumRun  | 15             | 2           | 10          | 13.15 ns | 0.098 ns | 0.144 ns |  1.29 |    0.03 |         - |          NA |
| MapUnknownError                 | MediumRun  | 15             | 2           | 10          | 13.87 ns | 0.095 ns | 0.133 ns |  1.36 |    0.03 |         - |          NA |
| MapMultipleValidationErrors     | MediumRun  | 15             | 2           | 10          | 53.86 ns | 0.509 ns | 0.762 ns |  5.27 |    0.12 |         - |          NA |
| MapMixedErrors                  | MediumRun  | 15             | 2           | 10          | 65.05 ns | 0.531 ns | 0.761 ns |  6.37 |    0.14 |         - |          NA |
| MapValidationError              | MediumRun  | 15             | 2           | 10          | 10.21 ns | 0.137 ns | 0.197 ns |  1.00 |    0.03 |         - |          NA |
