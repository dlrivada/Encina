```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.56GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 12.326 ns | 0.0594 ns | 0.0527 ns |  1.37 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 13.552 ns | 0.0521 ns | 0.0488 ns |  1.50 |    0.01 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     | 10.434 ns | 0.0715 ns | 0.0669 ns |  1.16 |    0.01 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 11.176 ns | 0.0876 ns | 0.0820 ns |  1.24 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 40.783 ns | 0.1620 ns | 0.1515 ns |  4.52 |    0.03 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 50.903 ns | 0.3683 ns | 0.3265 ns |  5.64 |    0.05 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  9.019 ns | 0.0666 ns | 0.0623 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     | 10.170 ns | 0.1511 ns | 0.1339 ns |  1.13 |    0.02 |         - |          NA |
|                                 |            |                |             |             |           |           |           |       |         |           |             |
| MapAuthorizationUnauthenticated | MediumRun  | 15             | 2           | 10          | 12.474 ns | 0.0556 ns | 0.0815 ns |  1.37 |    0.02 |         - |          NA |
| MapAuthorizationForbidden       | MediumRun  | 15             | 2           | 10          | 14.588 ns | 0.0994 ns | 0.1457 ns |  1.61 |    0.02 |         - |          NA |
| MapConflictError                | MediumRun  | 15             | 2           | 10          | 11.132 ns | 0.1505 ns | 0.2252 ns |  1.23 |    0.03 |         - |          NA |
| MapUnknownError                 | MediumRun  | 15             | 2           | 10          | 12.216 ns | 0.0810 ns | 0.1187 ns |  1.35 |    0.02 |         - |          NA |
| MapMultipleValidationErrors     | MediumRun  | 15             | 2           | 10          | 42.949 ns | 0.5192 ns | 0.7611 ns |  4.73 |    0.10 |         - |          NA |
| MapMixedErrors                  | MediumRun  | 15             | 2           | 10          | 49.287 ns | 0.3208 ns | 0.4801 ns |  5.43 |    0.08 |         - |          NA |
| MapValidationError              | MediumRun  | 15             | 2           | 10          |  9.079 ns | 0.0765 ns | 0.1072 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | MediumRun  | 15             | 2           | 10          | 10.413 ns | 0.1924 ns | 0.2819 ns |  1.15 |    0.03 |         - |          NA |
