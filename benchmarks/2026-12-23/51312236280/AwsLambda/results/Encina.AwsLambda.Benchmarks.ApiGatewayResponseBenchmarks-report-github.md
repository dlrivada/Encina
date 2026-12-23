```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.33 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ToCreatedResponse_Success    | DefaultJob | Default        | Default     | Default     | 426.61 ns |  4.266 ns | 3.991 ns |  1.08 | 0.0052 |     472 B |        0.98 |
| ToNoContentResponse_Success  | DefaultJob | Default        | Default     | Default     |  10.59 ns |  0.188 ns | 0.176 ns |  0.03 | 0.0006 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | DefaultJob | Default        | Default     | Default     | 394.70 ns |  0.996 ns | 0.832 ns |  1.00 | 0.0057 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | DefaultJob | Default        | Default     | Default     | 837.67 ns |  2.610 ns | 2.313 ns |  2.12 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | DefaultJob | Default        | Default     | Default     | 845.52 ns |  2.836 ns | 2.653 ns |  2.14 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | DefaultJob | Default        | Default     | Default     | 395.67 ns |  0.642 ns | 0.536 ns |  1.00 | 0.0057 |     480 B |        1.00 |
|                              |            |                |             |             |           |           |          |       |        |           |             |
| ToCreatedResponse_Success    | ShortRun   | 3              | 1           | 3           | 440.32 ns |  7.495 ns | 0.411 ns |  1.13 | 0.0052 |     472 B |        0.98 |
| ToNoContentResponse_Success  | ShortRun   | 3              | 1           | 3           |  11.79 ns |  0.785 ns | 0.043 ns |  0.03 | 0.0006 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | ShortRun   | 3              | 1           | 3           | 393.02 ns | 31.443 ns | 1.723 ns |  1.01 | 0.0057 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | ShortRun   | 3              | 1           | 3           | 798.24 ns | 38.138 ns | 2.090 ns |  2.05 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | ShortRun   | 3              | 1           | 3           | 799.08 ns | 41.386 ns | 2.268 ns |  2.05 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | ShortRun   | 3              | 1           | 3           | 389.71 ns | 28.489 ns | 1.562 ns |  1.00 | 0.0057 |     480 B |        1.00 |
