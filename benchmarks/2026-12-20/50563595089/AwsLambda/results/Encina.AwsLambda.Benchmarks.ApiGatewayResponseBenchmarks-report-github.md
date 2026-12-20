```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.65 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean         | Error      | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |-------------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ToCreatedResponse_Success    | DefaultJob | Default        | Default     | Default     |   523.254 ns |  2.8836 ns |  2.5562 ns |  1.09 |    0.01 | 0.0277 |     472 B |        0.98 |
| ToNoContentResponse_Success  | DefaultJob | Default        | Default     | Default     |     9.667 ns |  0.1709 ns |  0.1599 ns |  0.02 |    0.00 | 0.0029 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | DefaultJob | Default        | Default     | Default     |   482.773 ns |  2.5054 ns |  2.3435 ns |  1.00 |    0.01 | 0.0286 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | DefaultJob | Default        | Default     | Default     | 1,013.665 ns | 10.5620 ns |  8.8197 ns |  2.11 |    0.02 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | DefaultJob | Default        | Default     | Default     | 1,006.747 ns | 13.1209 ns | 12.2733 ns |  2.09 |    0.03 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | DefaultJob | Default        | Default     | Default     |   481.060 ns |  2.9647 ns |  2.6281 ns |  1.00 |    0.00 | 0.0286 |     480 B |        1.00 |
|                              |            |                |             |             |              |            |            |       |         |        |           |             |
| ToCreatedResponse_Success    | MediumRun  | 15             | 2           | 10          |   517.769 ns |  6.5771 ns |  9.8443 ns |  1.11 |    0.03 | 0.0277 |     472 B |        0.98 |
| ToNoContentResponse_Success  | MediumRun  | 15             | 2           | 10          |     9.668 ns |  0.0988 ns |  0.1479 ns |  0.02 |    0.00 | 0.0029 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | MediumRun  | 15             | 2           | 10          |   462.516 ns |  2.2334 ns |  3.1309 ns |  0.99 |    0.03 | 0.0286 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | MediumRun  | 15             | 2           | 10          |   989.482 ns | 10.7545 ns | 15.0763 ns |  2.11 |    0.06 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | MediumRun  | 15             | 2           | 10          |   979.446 ns |  9.1212 ns | 12.4853 ns |  2.09 |    0.06 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | MediumRun  | 15             | 2           | 10          |   468.423 ns |  8.3415 ns | 11.6937 ns |  1.00 |    0.00 | 0.0286 |     480 B |        1.00 |
