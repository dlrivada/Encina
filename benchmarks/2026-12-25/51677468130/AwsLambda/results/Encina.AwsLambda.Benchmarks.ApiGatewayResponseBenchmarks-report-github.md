```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |-----------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ToCreatedResponse_Success    | DefaultJob | Default        | Default     | Default     | 483.871 ns |  4.8673 ns |  4.5529 ns |  1.12 |    0.01 | 0.0277 |     472 B |        0.98 |
| ToNoContentResponse_Success  | DefaultJob | Default        | Default     | Default     |   9.440 ns |  0.1749 ns |  0.1636 ns |  0.02 |    0.00 | 0.0029 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | DefaultJob | Default        | Default     | Default     | 458.879 ns |  8.5785 ns |  8.0243 ns |  1.06 |    0.02 | 0.0286 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | DefaultJob | Default        | Default     | Default     | 938.364 ns | 15.3339 ns | 14.3434 ns |  2.17 |    0.04 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | DefaultJob | Default        | Default     | Default     | 913.085 ns |  9.4850 ns |  8.8722 ns |  2.11 |    0.03 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | DefaultJob | Default        | Default     | Default     | 433.070 ns |  4.3744 ns |  3.8778 ns |  1.00 |    0.00 | 0.0286 |     480 B |        1.00 |
|                              |            |                |             |             |            |            |            |       |         |        |           |             |
| ToCreatedResponse_Success    | MediumRun  | 15             | 2           | 10          | 498.374 ns |  5.7441 ns |  8.4197 ns |  1.13 |    0.03 | 0.0277 |     472 B |        0.98 |
| ToNoContentResponse_Success  | MediumRun  | 15             | 2           | 10          |   9.836 ns |  0.2865 ns |  0.4289 ns |  0.02 |    0.00 | 0.0029 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | MediumRun  | 15             | 2           | 10          | 441.534 ns |  4.8088 ns |  7.0487 ns |  1.00 |    0.03 | 0.0286 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | MediumRun  | 15             | 2           | 10          | 944.805 ns |  4.9173 ns |  7.2077 ns |  2.15 |    0.05 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | MediumRun  | 15             | 2           | 10          | 892.233 ns |  9.1294 ns | 13.3818 ns |  2.03 |    0.05 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | MediumRun  | 15             | 2           | 10          | 440.310 ns |  6.0110 ns |  8.9969 ns |  1.00 |    0.00 | 0.0286 |     480 B |        1.00 |
