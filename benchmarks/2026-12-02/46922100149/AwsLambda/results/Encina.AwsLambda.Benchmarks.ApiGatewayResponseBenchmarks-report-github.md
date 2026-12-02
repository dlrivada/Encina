```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.11 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |-----------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ToCreatedResponse_Success    | DefaultJob | Default        | Default     | Default     | 430.372 ns |   7.4711 ns |  6.6229 ns |  1.15 |    0.03 | 0.0281 |     472 B |        0.98 |
| ToNoContentResponse_Success  | DefaultJob | Default        | Default     | Default     |   8.003 ns |   0.1492 ns |  0.1323 ns |  0.02 |    0.00 | 0.0029 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | DefaultJob | Default        | Default     | Default     | 362.856 ns |   5.3686 ns |  4.1915 ns |  0.97 |    0.02 | 0.0286 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | DefaultJob | Default        | Default     | Default     | 768.220 ns |   5.5012 ns |  4.5937 ns |  2.05 |    0.04 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | DefaultJob | Default        | Default     | Default     | 743.913 ns |  14.7296 ns | 19.1526 ns |  1.98 |    0.06 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | DefaultJob | Default        | Default     | Default     | 374.977 ns |   6.0217 ns |  6.6931 ns |  1.00 |    0.00 | 0.0286 |     480 B |        1.00 |
|                              |            |                |             |             |            |             |            |       |         |        |           |             |
| ToCreatedResponse_Success    | ShortRun   | 3              | 1           | 3           | 427.475 ns |  95.9344 ns |  5.2585 ns |  1.10 |    0.03 | 0.0281 |     472 B |        0.98 |
| ToNoContentResponse_Success  | ShortRun   | 3              | 1           | 3           |   8.362 ns |  11.0328 ns |  0.6047 ns |  0.02 |    0.00 | 0.0029 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | ShortRun   | 3              | 1           | 3           | 395.056 ns |  87.7299 ns |  4.8088 ns |  1.02 |    0.03 | 0.0286 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | ShortRun   | 3              | 1           | 3           | 771.652 ns | 129.7668 ns |  7.1130 ns |  1.99 |    0.05 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | ShortRun   | 3              | 1           | 3           | 767.688 ns | 154.6701 ns |  8.4780 ns |  1.98 |    0.05 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | ShortRun   | 3              | 1           | 3           | 387.779 ns | 208.8974 ns | 11.4504 ns |  1.00 |    0.00 | 0.0286 |     480 B |        1.00 |
