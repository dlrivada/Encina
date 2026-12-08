```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.62 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |------------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ToCreatedResponse_Success    | DefaultJob | Default        | Default     | Default     |   750.18 ns |   3.477 ns |  3.253 ns |  1.13 |    0.01 | 0.0277 |     472 B |        0.98 |
| ToNoContentResponse_Success  | DefaultJob | Default        | Default     | Default     |    14.08 ns |   0.280 ns |  0.392 ns |  0.02 |    0.00 | 0.0029 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | DefaultJob | Default        | Default     | Default     |   667.60 ns |   4.311 ns |  3.821 ns |  1.01 |    0.01 | 0.0286 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | DefaultJob | Default        | Default     | Default     | 1,350.13 ns |   7.336 ns |  6.503 ns |  2.04 |    0.01 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | DefaultJob | Default        | Default     | Default     | 1,340.90 ns |  13.563 ns | 12.687 ns |  2.02 |    0.02 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | DefaultJob | Default        | Default     | Default     |   663.31 ns |   3.446 ns |  2.878 ns |  1.00 |    0.00 | 0.0286 |     480 B |        1.00 |
|                              |            |                |             |             |             |            |           |       |         |        |           |             |
| ToCreatedResponse_Success    | ShortRun   | 3              | 1           | 3           |   746.37 ns | 146.282 ns |  8.018 ns |  1.13 |    0.01 | 0.0277 |     472 B |        0.98 |
| ToNoContentResponse_Success  | ShortRun   | 3              | 1           | 3           |    13.80 ns |   8.591 ns |  0.471 ns |  0.02 |    0.00 | 0.0029 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | ShortRun   | 3              | 1           | 3           |   651.57 ns |  78.670 ns |  4.312 ns |  0.98 |    0.01 | 0.0286 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | ShortRun   | 3              | 1           | 3           | 1,363.67 ns | 205.594 ns | 11.269 ns |  2.06 |    0.02 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | ShortRun   | 3              | 1           | 3           | 1,346.56 ns |  85.498 ns |  4.686 ns |  2.03 |    0.01 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | ShortRun   | 3              | 1           | 3           |   661.91 ns |  80.231 ns |  4.398 ns |  1.00 |    0.00 | 0.0286 |     480 B |        1.00 |
