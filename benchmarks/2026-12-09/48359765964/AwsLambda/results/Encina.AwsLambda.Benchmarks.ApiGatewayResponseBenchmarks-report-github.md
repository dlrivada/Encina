```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.21 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |-----------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ToCreatedResponse_Success    | DefaultJob | Default        | Default     | Default     | 494.957 ns |   3.6748 ns |  3.2576 ns |  1.09 |    0.01 | 0.0277 |     472 B |        0.98 |
| ToNoContentResponse_Success  | DefaultJob | Default        | Default     | Default     |   8.934 ns |   0.1227 ns |  0.1024 ns |  0.02 |    0.00 | 0.0029 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | DefaultJob | Default        | Default     | Default     | 448.086 ns |   3.3930 ns |  3.0078 ns |  0.99 |    0.01 | 0.0286 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | DefaultJob | Default        | Default     | Default     | 893.095 ns |   9.7315 ns |  9.1029 ns |  1.97 |    0.02 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | DefaultJob | Default        | Default     | Default     | 912.570 ns |  13.5773 ns | 12.7002 ns |  2.02 |    0.03 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | DefaultJob | Default        | Default     | Default     | 452.560 ns |   2.4193 ns |  2.1446 ns |  1.00 |    0.00 | 0.0286 |     480 B |        1.00 |
|                              |            |                |             |             |            |             |            |       |         |        |           |             |
| ToCreatedResponse_Success    | ShortRun   | 3              | 1           | 3           | 493.259 ns |  36.1320 ns |  1.9805 ns |  1.09 |    0.01 | 0.0277 |     472 B |        0.98 |
| ToNoContentResponse_Success  | ShortRun   | 3              | 1           | 3           |   9.004 ns |   3.3952 ns |  0.1861 ns |  0.02 |    0.00 | 0.0029 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | ShortRun   | 3              | 1           | 3           | 449.589 ns |  73.7456 ns |  4.0422 ns |  0.99 |    0.01 | 0.0286 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | ShortRun   | 3              | 1           | 3           | 875.738 ns |  37.4920 ns |  2.0551 ns |  1.93 |    0.01 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | ShortRun   | 3              | 1           | 3           | 938.078 ns | 125.3006 ns |  6.8681 ns |  2.07 |    0.01 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | ShortRun   | 3              | 1           | 3           | 452.819 ns |  30.9295 ns |  1.6954 ns |  1.00 |    0.00 | 0.0286 |     480 B |        1.00 |
