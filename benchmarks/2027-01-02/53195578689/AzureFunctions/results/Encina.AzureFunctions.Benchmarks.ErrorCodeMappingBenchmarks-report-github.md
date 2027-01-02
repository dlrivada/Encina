```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 11.243 ns | 0.0651 ns | 0.0543 ns |  1.45 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 12.459 ns | 0.0150 ns | 0.0141 ns |  1.61 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  8.826 ns | 0.0214 ns | 0.0189 ns |  1.14 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 10.003 ns | 0.0206 ns | 0.0182 ns |  1.29 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 36.761 ns | 0.0736 ns | 0.0689 ns |  4.75 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 44.640 ns | 0.1073 ns | 0.0951 ns |  5.76 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  7.744 ns | 0.0046 ns | 0.0039 ns |  1.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  8.461 ns | 0.0080 ns | 0.0063 ns |  1.09 |         - |          NA |
|                                 |            |                |             |             |           |           |           |       |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           | 11.381 ns | 0.2196 ns | 0.0120 ns |  1.38 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           | 13.229 ns | 0.0509 ns | 0.0028 ns |  1.61 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           |  9.980 ns | 0.3684 ns | 0.0202 ns |  1.21 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           | 10.941 ns | 0.2550 ns | 0.0140 ns |  1.33 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 38.130 ns | 2.2773 ns | 0.1248 ns |  4.63 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 43.567 ns | 0.5218 ns | 0.0286 ns |  5.29 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  8.238 ns | 0.0152 ns | 0.0008 ns |  1.00 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  9.275 ns | 0.2556 ns | 0.0140 ns |  1.13 |         - |          NA |
