```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                               | Mean     | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------------- |---------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Get assessment by ID&#39;                               | 988.2 ns | 828.9 ns | 45.43 ns |  1.00 |    0.00 |    1 | 0.0038 | 0.0019 |     424 B |        1.00 |
| &#39;Get assessment by request type (pipeline hot-path)&#39; | 957.8 ns | 957.3 ns | 52.47 ns |  0.97 |    0.06 |    1 | 0.0038 | 0.0019 |     392 B |        0.92 |
| &#39;Get expired assessments&#39;                            | 958.5 ns | 232.1 ns | 12.72 ns |  0.97 |    0.04 |    1 | 0.0038 | 0.0029 |     400 B |        0.94 |
| &#39;Get all assessments&#39;                                | 935.6 ns | 859.1 ns | 47.09 ns |  0.95 |    0.06 |    1 | 0.0038 | 0.0029 |     400 B |        0.94 |
