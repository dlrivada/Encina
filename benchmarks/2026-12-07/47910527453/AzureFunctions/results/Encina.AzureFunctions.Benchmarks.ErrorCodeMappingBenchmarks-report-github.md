```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.68 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     |  8.596 ns |  0.0853 ns | 0.0798 ns |  1.43 |    0.03 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 10.317 ns |  0.1229 ns | 0.1089 ns |  1.72 |    0.04 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  6.998 ns |  0.1384 ns | 0.1593 ns |  1.17 |    0.03 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     |  7.984 ns |  0.1594 ns | 0.1772 ns |  1.33 |    0.04 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 31.032 ns |  0.5890 ns | 0.5509 ns |  5.18 |    0.14 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 34.852 ns |  0.6660 ns | 0.6541 ns |  5.81 |    0.16 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  5.998 ns |  0.1181 ns | 0.1213 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  6.385 ns |  0.0638 ns | 0.0566 ns |  1.07 |    0.02 |         - |          NA |
|                                 |            |                |             |             |           |            |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           |  9.065 ns |  3.0236 ns | 0.1657 ns |  1.57 |    0.04 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           | 10.687 ns |  5.2632 ns | 0.2885 ns |  1.85 |    0.05 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           |  7.214 ns |  1.6313 ns | 0.0894 ns |  1.25 |    0.02 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           |  8.254 ns |  2.3411 ns | 0.1283 ns |  1.43 |    0.03 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 32.420 ns | 19.2849 ns | 1.0571 ns |  5.61 |    0.18 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 35.863 ns |  7.3378 ns | 0.4022 ns |  6.20 |    0.12 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  5.784 ns |  1.9652 ns | 0.1077 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  6.428 ns |  1.9710 ns | 0.1080 ns |  1.11 |    0.02 |         - |          NA |
