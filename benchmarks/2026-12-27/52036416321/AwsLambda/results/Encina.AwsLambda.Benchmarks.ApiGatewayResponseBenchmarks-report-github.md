```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error     | StdDev    | Median      | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |------------:|----------:|----------:|------------:|------:|--------:|-------:|----------:|------------:|
| ToCreatedResponse_Success    | DefaultJob | Default        | Default     | Default     |   587.10 ns |  4.404 ns |  4.120 ns |   584.80 ns |  1.13 |    0.01 | 0.0048 |     472 B |        0.98 |
| ToNoContentResponse_Success  | DefaultJob | Default        | Default     | Default     |    15.41 ns |  0.065 ns |  0.060 ns |    15.40 ns |  0.03 |    0.00 | 0.0006 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | DefaultJob | Default        | Default     | Default     |   520.32 ns |  1.994 ns |  1.665 ns |   519.85 ns |  1.00 |    0.00 | 0.0057 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | DefaultJob | Default        | Default     | Default     | 1,054.92 ns |  4.776 ns |  4.468 ns | 1,053.81 ns |  2.03 |    0.01 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | DefaultJob | Default        | Default     | Default     | 1,079.86 ns | 13.074 ns | 12.229 ns | 1,074.10 ns |  2.08 |    0.02 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | DefaultJob | Default        | Default     | Default     |   519.36 ns |  1.312 ns |  1.227 ns |   519.68 ns |  1.00 |    0.00 | 0.0057 |     480 B |        1.00 |
|                              |            |                |             |             |             |           |           |             |       |         |        |           |             |
| ToCreatedResponse_Success    | MediumRun  | 15             | 2           | 10          |   586.49 ns |  0.894 ns |  1.283 ns |   586.82 ns |  1.14 |    0.01 | 0.0048 |     472 B |        0.98 |
| ToNoContentResponse_Success  | MediumRun  | 15             | 2           | 10          |    14.80 ns |  0.426 ns |  0.610 ns |    14.78 ns |  0.03 |    0.00 | 0.0006 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | MediumRun  | 15             | 2           | 10          |   517.30 ns |  1.729 ns |  2.535 ns |   517.06 ns |  1.00 |    0.01 | 0.0057 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | MediumRun  | 15             | 2           | 10          | 1,064.21 ns | 16.222 ns | 22.741 ns | 1,079.45 ns |  2.06 |    0.04 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | MediumRun  | 15             | 2           | 10          | 1,057.40 ns | 10.829 ns | 15.874 ns | 1,050.48 ns |  2.05 |    0.03 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | MediumRun  | 15             | 2           | 10          |   516.03 ns |  1.844 ns |  2.703 ns |   515.27 ns |  1.00 |    0.00 | 0.0057 |     480 B |        1.00 |
