```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.24GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.08 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error     | StdDev    | Median      | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |------------:|----------:|----------:|------------:|------:|--------:|-------:|----------:|------------:|
| ToCreatedResponse_Success    | DefaultJob | Default        | Default     | Default     |   799.20 ns |  6.481 ns |  6.062 ns |   800.76 ns |  1.14 |    0.01 | 0.0181 |     472 B |        0.98 |
| ToNoContentResponse_Success  | DefaultJob | Default        | Default     | Default     |    17.89 ns |  0.162 ns |  0.152 ns |    17.89 ns |  0.03 |    0.00 | 0.0019 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | DefaultJob | Default        | Default     | Default     |   693.80 ns |  2.533 ns |  2.369 ns |   693.57 ns |  0.99 |    0.01 | 0.0191 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | DefaultJob | Default        | Default     | Default     | 1,522.73 ns |  5.274 ns |  4.675 ns | 1,522.38 ns |  2.18 |    0.01 | 0.0458 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | DefaultJob | Default        | Default     | Default     | 1,537.99 ns |  4.889 ns |  4.083 ns | 1,537.44 ns |  2.20 |    0.01 | 0.0458 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | DefaultJob | Default        | Default     | Default     |   699.79 ns |  4.277 ns |  4.001 ns |   698.62 ns |  1.00 |    0.00 | 0.0191 |     480 B |        1.00 |
|                              |            |                |             |             |             |           |           |             |       |         |        |           |             |
| ToCreatedResponse_Success    | MediumRun  | 15             | 2           | 10          |   830.51 ns | 11.785 ns | 17.274 ns |   836.62 ns |  1.19 |    0.03 | 0.0181 |     472 B |        0.98 |
| ToNoContentResponse_Success  | MediumRun  | 15             | 2           | 10          |    18.98 ns |  0.125 ns |  0.183 ns |    18.98 ns |  0.03 |    0.00 | 0.0019 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | MediumRun  | 15             | 2           | 10          |   701.28 ns |  8.521 ns | 12.490 ns |   701.61 ns |  1.00 |    0.02 | 0.0191 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | MediumRun  | 15             | 2           | 10          | 1,549.68 ns |  6.905 ns | 10.122 ns | 1,553.48 ns |  2.21 |    0.02 | 0.0458 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | MediumRun  | 15             | 2           | 10          | 1,539.61 ns | 18.938 ns | 26.549 ns | 1,558.40 ns |  2.20 |    0.04 | 0.0458 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | MediumRun  | 15             | 2           | 10          |   699.78 ns |  2.527 ns |  3.782 ns |   698.38 ns |  1.00 |    0.00 | 0.0191 |     480 B |        1.00 |
