```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.02 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |-----------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ToCreatedResponse_Success    | DefaultJob | Default        | Default     | Default     | 424.729 ns |   4.1368 ns |  3.6672 ns |  1.18 |    0.02 | 0.0281 |     472 B |        0.98 |
| ToNoContentResponse_Success  | DefaultJob | Default        | Default     | Default     |   7.975 ns |   0.1584 ns |  0.1695 ns |  0.02 |    0.00 | 0.0029 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | DefaultJob | Default        | Default     | Default     | 366.185 ns |   2.6106 ns |  2.1800 ns |  1.02 |    0.02 | 0.0286 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | DefaultJob | Default        | Default     | Default     | 727.867 ns |  12.9052 ns | 12.0715 ns |  2.02 |    0.05 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | DefaultJob | Default        | Default     | Default     | 730.307 ns |  14.5486 ns | 21.7756 ns |  2.03 |    0.07 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | DefaultJob | Default        | Default     | Default     | 360.642 ns |   6.6039 ns |  5.8542 ns |  1.00 |    0.00 | 0.0286 |     480 B |        1.00 |
|                              |            |                |             |             |            |             |            |       |         |        |           |             |
| ToCreatedResponse_Success    | ShortRun   | 3              | 1           | 3           | 405.374 ns |  88.1149 ns |  4.8299 ns |  1.13 |    0.01 | 0.0281 |     472 B |        0.98 |
| ToNoContentResponse_Success  | ShortRun   | 3              | 1           | 3           |   7.827 ns |   3.0959 ns |  0.1697 ns |  0.02 |    0.00 | 0.0029 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | ShortRun   | 3              | 1           | 3           | 374.444 ns | 212.6757 ns | 11.6575 ns |  1.04 |    0.03 | 0.0286 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | ShortRun   | 3              | 1           | 3           | 759.922 ns | 332.0482 ns | 18.2007 ns |  2.11 |    0.04 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | ShortRun   | 3              | 1           | 3           | 715.315 ns | 137.0920 ns |  7.5145 ns |  1.99 |    0.02 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | ShortRun   | 3              | 1           | 3           | 359.597 ns |  29.7083 ns |  1.6284 ns |  1.00 |    0.00 | 0.0286 |     480 B |        1.00 |
