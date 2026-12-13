```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.8 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |------------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ToCreatedResponse_Success    | DefaultJob | Default        | Default     | Default     |   769.27 ns |  3.019 ns |  2.357 ns |  1.12 |    0.01 | 0.0277 |     472 B |        0.98 |
| ToNoContentResponse_Success  | DefaultJob | Default        | Default     | Default     |    12.65 ns |  0.252 ns |  0.498 ns |  0.02 |    0.00 | 0.0029 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | DefaultJob | Default        | Default     | Default     |   679.14 ns |  3.939 ns |  3.492 ns |  0.99 |    0.01 | 0.0286 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | DefaultJob | Default        | Default     | Default     | 1,323.66 ns | 10.791 ns |  9.566 ns |  1.93 |    0.02 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | DefaultJob | Default        | Default     | Default     | 1,361.91 ns |  5.200 ns |  4.342 ns |  1.99 |    0.01 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | DefaultJob | Default        | Default     | Default     |   684.39 ns |  4.145 ns |  3.877 ns |  1.00 |    0.00 | 0.0286 |     480 B |        1.00 |
|                              |            |                |             |             |             |           |           |       |         |        |           |             |
| ToCreatedResponse_Success    | MediumRun  | 15             | 2           | 10          |   748.51 ns |  7.222 ns | 10.586 ns |  1.12 |    0.02 | 0.0277 |     472 B |        0.98 |
| ToNoContentResponse_Success  | MediumRun  | 15             | 2           | 10          |    12.58 ns |  0.202 ns |  0.302 ns |  0.02 |    0.00 | 0.0029 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | MediumRun  | 15             | 2           | 10          |   666.85 ns |  2.164 ns |  3.172 ns |  1.00 |    0.01 | 0.0286 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | MediumRun  | 15             | 2           | 10          | 1,319.81 ns |  5.898 ns |  8.459 ns |  1.98 |    0.02 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | MediumRun  | 15             | 2           | 10          | 1,375.81 ns | 10.963 ns | 15.369 ns |  2.06 |    0.03 | 0.0687 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | MediumRun  | 15             | 2           | 10          |   667.38 ns |  3.764 ns |  5.634 ns |  1.00 |    0.00 | 0.0286 |     480 B |        1.00 |
