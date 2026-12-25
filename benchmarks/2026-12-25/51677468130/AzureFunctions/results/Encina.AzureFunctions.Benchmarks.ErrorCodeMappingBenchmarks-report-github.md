```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.76 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 11.266 ns | 0.0226 ns | 0.0189 ns | 11.265 ns |  1.45 |    0.00 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 12.518 ns | 0.0348 ns | 0.0325 ns | 12.517 ns |  1.61 |    0.00 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  8.852 ns | 0.0232 ns | 0.0206 ns |  8.853 ns |  1.14 |    0.00 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 10.049 ns | 0.0125 ns | 0.0111 ns | 10.050 ns |  1.29 |    0.00 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 36.968 ns | 0.0888 ns | 0.0787 ns | 36.967 ns |  4.76 |    0.01 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 44.954 ns | 0.0740 ns | 0.0693 ns | 44.942 ns |  5.79 |    0.01 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  7.769 ns | 0.0093 ns | 0.0087 ns |  7.768 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  8.494 ns | 0.0232 ns | 0.0205 ns |  8.486 ns |  1.09 |    0.00 |         - |          NA |
|                                 |            |                |             |             |           |           |           |           |       |         |           |             |
| MapAuthorizationUnauthenticated | MediumRun  | 15             | 2           | 10          | 11.401 ns | 0.0177 ns | 0.0260 ns | 11.405 ns |  1.39 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | MediumRun  | 15             | 2           | 10          | 13.232 ns | 0.0111 ns | 0.0163 ns | 13.232 ns |  1.61 |    0.01 |         - |          NA |
| MapConflictError                | MediumRun  | 15             | 2           | 10          |  9.841 ns | 0.1175 ns | 0.1685 ns |  9.831 ns |  1.20 |    0.02 |         - |          NA |
| MapUnknownError                 | MediumRun  | 15             | 2           | 10          | 10.832 ns | 0.1171 ns | 0.1642 ns | 10.961 ns |  1.32 |    0.02 |         - |          NA |
| MapMultipleValidationErrors     | MediumRun  | 15             | 2           | 10          | 38.237 ns | 0.1019 ns | 0.1462 ns | 38.262 ns |  4.65 |    0.03 |         - |          NA |
| MapMixedErrors                  | MediumRun  | 15             | 2           | 10          | 43.516 ns | 0.1329 ns | 0.1949 ns | 43.478 ns |  5.29 |    0.03 |         - |          NA |
| MapValidationError              | MediumRun  | 15             | 2           | 10          |  8.228 ns | 0.0241 ns | 0.0360 ns |  8.243 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | MediumRun  | 15             | 2           | 10          |  9.243 ns | 0.0280 ns | 0.0419 ns |  9.242 ns |  1.12 |    0.01 |         - |          NA |
