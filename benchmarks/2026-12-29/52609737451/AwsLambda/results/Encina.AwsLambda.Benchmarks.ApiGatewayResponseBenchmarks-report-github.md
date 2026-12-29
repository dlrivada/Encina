```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |------------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ToCreatedResponse_Success    | DefaultJob | Default        | Default     | Default     |   602.18 ns |   3.115 ns |  2.914 ns |  1.10 |    0.01 | 0.0048 |     472 B |        0.98 |
| ToNoContentResponse_Success  | DefaultJob | Default        | Default     | Default     |    15.74 ns |   0.028 ns |  0.025 ns |  0.03 |    0.00 | 0.0006 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | DefaultJob | Default        | Default     | Default     |   534.01 ns |   1.732 ns |  1.536 ns |  0.97 |    0.00 | 0.0057 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | DefaultJob | Default        | Default     | Default     | 1,106.67 ns |   3.551 ns |  3.148 ns |  2.02 |    0.01 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | DefaultJob | Default        | Default     | Default     | 1,092.33 ns |   3.858 ns |  3.221 ns |  1.99 |    0.01 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | DefaultJob | Default        | Default     | Default     |   548.49 ns |   0.932 ns |  0.728 ns |  1.00 |    0.00 | 0.0057 |     480 B |        1.00 |
|                              |            |                |             |             |             |            |           |       |         |        |           |             |
| ToCreatedResponse_Success    | ShortRun   | 3              | 1           | 3           |   603.84 ns |   8.818 ns |  0.483 ns |  1.14 |    0.01 | 0.0048 |     472 B |        0.98 |
| ToNoContentResponse_Success  | ShortRun   | 3              | 1           | 3           |    14.52 ns |   0.791 ns |  0.043 ns |  0.03 |    0.00 | 0.0006 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | ShortRun   | 3              | 1           | 3           |   540.60 ns |  19.681 ns |  1.079 ns |  1.02 |    0.01 | 0.0057 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | ShortRun   | 3              | 1           | 3           | 1,088.20 ns | 282.394 ns | 15.479 ns |  2.05 |    0.03 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | ShortRun   | 3              | 1           | 3           | 1,083.19 ns | 144.541 ns |  7.923 ns |  2.04 |    0.02 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | ShortRun   | 3              | 1           | 3           |   531.95 ns |  68.615 ns |  3.761 ns |  1.00 |    0.00 | 0.0057 |     480 B |        1.00 |
