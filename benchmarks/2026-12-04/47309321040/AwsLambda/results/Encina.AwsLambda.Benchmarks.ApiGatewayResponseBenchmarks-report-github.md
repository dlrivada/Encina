```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |----------:|-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ToCreatedResponse_Success    | DefaultJob | Default        | Default     | Default     | 454.82 ns |   4.388 ns |  3.426 ns | 454.17 ns |  1.08 |    0.01 | 0.0052 |     472 B |        0.98 |
| ToNoContentResponse_Success  | DefaultJob | Default        | Default     | Default     |  14.04 ns |   0.275 ns |  0.386 ns |  13.96 ns |  0.03 |    0.00 | 0.0006 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | DefaultJob | Default        | Default     | Default     | 423.84 ns |   6.819 ns |  5.694 ns | 421.78 ns |  1.01 |    0.02 | 0.0057 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | DefaultJob | Default        | Default     | Default     | 883.01 ns |  17.007 ns | 24.391 ns | 870.14 ns |  2.09 |    0.06 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | DefaultJob | Default        | Default     | Default     | 899.04 ns |   9.609 ns |  8.024 ns | 897.44 ns |  2.13 |    0.03 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | DefaultJob | Default        | Default     | Default     | 421.56 ns |   6.356 ns |  4.962 ns | 419.99 ns |  1.00 |    0.00 | 0.0057 |     480 B |        1.00 |
|                              |            |                |             |             |           |            |           |           |       |         |        |           |             |
| ToCreatedResponse_Success    | ShortRun   | 3              | 1           | 3           | 446.47 ns | 232.850 ns | 12.763 ns | 442.62 ns |  0.97 |    0.02 | 0.0052 |     472 B |        0.98 |
| ToNoContentResponse_Success  | ShortRun   | 3              | 1           | 3           |  14.99 ns |   1.547 ns |  0.085 ns |  14.97 ns |  0.03 |    0.00 | 0.0006 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | ShortRun   | 3              | 1           | 3           | 457.94 ns | 126.309 ns |  6.923 ns | 455.99 ns |  0.99 |    0.01 | 0.0057 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | ShortRun   | 3              | 1           | 3           | 874.76 ns | 587.685 ns | 32.213 ns | 889.77 ns |  1.90 |    0.06 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | ShortRun   | 3              | 1           | 3           | 807.19 ns |  85.174 ns |  4.669 ns | 807.83 ns |  1.75 |    0.02 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | ShortRun   | 3              | 1           | 3           | 461.38 ns |  68.991 ns |  3.782 ns | 461.43 ns |  1.00 |    0.00 | 0.0057 |     480 B |        1.00 |
