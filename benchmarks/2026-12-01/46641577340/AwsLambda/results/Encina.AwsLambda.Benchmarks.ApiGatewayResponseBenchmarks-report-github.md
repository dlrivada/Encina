```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.02 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |------------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ToCreatedResponse_Success    | DefaultJob | Default        | Default     | Default     |   616.26 ns |   4.148 ns |  3.677 ns |  1.10 |    0.01 | 0.0048 |     472 B |        0.98 |
| ToNoContentResponse_Success  | DefaultJob | Default        | Default     | Default     |    16.62 ns |   0.156 ns |  0.146 ns |  0.03 |    0.00 | 0.0006 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | DefaultJob | Default        | Default     | Default     |   584.67 ns |   4.375 ns |  3.878 ns |  1.05 |    0.01 | 0.0057 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | DefaultJob | Default        | Default     | Default     | 1,137.55 ns |   4.863 ns |  4.311 ns |  2.04 |    0.01 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | DefaultJob | Default        | Default     | Default     | 1,117.42 ns |   7.269 ns |  6.800 ns |  2.00 |    0.02 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | DefaultJob | Default        | Default     | Default     |   558.72 ns |   3.540 ns |  3.311 ns |  1.00 |    0.00 | 0.0057 |     480 B |        1.00 |
|                              |            |                |             |             |             |            |           |       |         |        |           |             |
| ToCreatedResponse_Success    | ShortRun   | 3              | 1           | 3           |   601.98 ns |  35.536 ns |  1.948 ns |  1.00 |    0.01 | 0.0048 |     472 B |        0.98 |
| ToNoContentResponse_Success  | ShortRun   | 3              | 1           | 3           |    17.79 ns |   1.524 ns |  0.084 ns |  0.03 |    0.00 | 0.0006 |      48 B |        0.10 |
| ToHttpApiResponse_Success    | ShortRun   | 3              | 1           | 3           |   635.64 ns |  57.827 ns |  3.170 ns |  1.05 |    0.01 | 0.0057 |     480 B |        1.00 |
| ToHttpApiResponse_Error      | ShortRun   | 3              | 1           | 3           | 1,112.42 ns |  73.513 ns |  4.029 ns |  1.84 |    0.02 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Error   | ShortRun   | 3              | 1           | 3           | 1,112.50 ns | 233.731 ns | 12.812 ns |  1.84 |    0.03 | 0.0134 |    1160 B |        2.42 |
| ToApiGatewayResponse_Success | ShortRun   | 3              | 1           | 3           |   604.42 ns | 122.558 ns |  6.718 ns |  1.00 |    0.00 | 0.0057 |     480 B |        1.00 |
