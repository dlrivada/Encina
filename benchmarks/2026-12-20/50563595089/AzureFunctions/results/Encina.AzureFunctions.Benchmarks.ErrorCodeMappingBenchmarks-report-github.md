```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 11.245 ns | 0.0291 ns | 0.0258 ns | 11.241 ns |  1.45 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 12.560 ns | 0.0290 ns | 0.0272 ns | 12.569 ns |  1.62 |    0.01 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  8.863 ns | 0.0360 ns | 0.0337 ns |  8.852 ns |  1.14 |    0.01 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 12.459 ns | 0.0335 ns | 0.0313 ns | 12.459 ns |  1.60 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 37.052 ns | 0.1051 ns | 0.0983 ns | 37.032 ns |  4.77 |    0.02 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 45.093 ns | 0.1391 ns | 0.1301 ns | 45.102 ns |  5.80 |    0.02 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  7.775 ns | 0.0265 ns | 0.0248 ns |  7.777 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  8.522 ns | 0.0158 ns | 0.0147 ns |  8.518 ns |  1.10 |    0.00 |         - |          NA |
|                                 |            |                |             |             |           |           |           |           |       |         |           |             |
| MapAuthorizationUnauthenticated | MediumRun  | 15             | 2           | 10          | 11.475 ns | 0.0244 ns | 0.0365 ns | 11.478 ns |  1.39 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | MediumRun  | 15             | 2           | 10          | 13.269 ns | 0.0309 ns | 0.0453 ns | 13.265 ns |  1.61 |    0.01 |         - |          NA |
| MapConflictError                | MediumRun  | 15             | 2           | 10          |  9.877 ns | 0.1254 ns | 0.1839 ns |  9.988 ns |  1.20 |    0.02 |         - |          NA |
| MapUnknownError                 | MediumRun  | 15             | 2           | 10          | 10.880 ns | 0.1018 ns | 0.1427 ns | 10.836 ns |  1.32 |    0.02 |         - |          NA |
| MapMultipleValidationErrors     | MediumRun  | 15             | 2           | 10          | 38.592 ns | 0.1701 ns | 0.2546 ns | 38.696 ns |  4.68 |    0.04 |         - |          NA |
| MapMixedErrors                  | MediumRun  | 15             | 2           | 10          | 44.162 ns | 0.5143 ns | 0.7698 ns | 44.116 ns |  5.36 |    0.10 |         - |          NA |
| MapValidationError              | MediumRun  | 15             | 2           | 10          |  8.244 ns | 0.0261 ns | 0.0383 ns |  8.232 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | MediumRun  | 15             | 2           | 10          |  9.262 ns | 0.0315 ns | 0.0472 ns |  9.268 ns |  1.12 |    0.01 |         - |          NA |
