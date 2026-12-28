```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.98 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ToCreatedResponse_Success    | DefaultJob | Default        | Default     | Default     | 436.20 ns |  1.332 ns | 1.112 ns |  1.12 | 0.0052 |     472 B |        0.98 |
| ToNoContentResponse_Success  | DefaultJob | Default        | Default     | Default     |  10.47 ns |  0.182 ns | 0.152 ns |  0.03 | 0.0006 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | DefaultJob | Default        | Default     | Default     | 387.26 ns |  0.675 ns | 0.598 ns |  0.99 | 0.0057 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | DefaultJob | Default        | Default     | Default     | 796.46 ns |  2.694 ns | 2.388 ns |  2.04 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | DefaultJob | Default        | Default     | Default     | 794.58 ns |  5.889 ns | 5.509 ns |  2.04 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | DefaultJob | Default        | Default     | Default     | 389.73 ns |  1.099 ns | 1.028 ns |  1.00 | 0.0057 |     480 B |        1.00 |
|                              |            |                |             |             |           |           |          |       |        |           |             |
| ToCreatedResponse_Success    | ShortRun   | 3              | 1           | 3           | 438.99 ns |  6.649 ns | 0.364 ns |  1.05 | 0.0052 |     472 B |        0.98 |
| ToNoContentResponse_Success  | ShortRun   | 3              | 1           | 3           |  10.98 ns |  5.850 ns | 0.321 ns |  0.03 | 0.0006 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | ShortRun   | 3              | 1           | 3           | 386.23 ns | 26.757 ns | 1.467 ns |  0.93 | 0.0057 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | ShortRun   | 3              | 1           | 3           | 795.35 ns | 33.738 ns | 1.849 ns |  1.91 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | ShortRun   | 3              | 1           | 3           | 789.68 ns | 89.557 ns | 4.909 ns |  1.90 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | ShortRun   | 3              | 1           | 3           | 416.19 ns | 14.310 ns | 0.784 ns |  1.00 | 0.0057 |     480 B |        1.00 |
