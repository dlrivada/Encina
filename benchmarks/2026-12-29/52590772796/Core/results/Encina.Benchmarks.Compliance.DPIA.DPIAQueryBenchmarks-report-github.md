```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                               | Mean     | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------------- |---------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Get assessment by ID&#39;                               | 998.4 ns |   295.0 ns | 16.17 ns |  1.00 |    0.00 |    1 | 0.0038 | 0.0019 |     424 B |        1.00 |
| &#39;Get assessment by request type (pipeline hot-path)&#39; | 859.8 ns | 1,287.8 ns | 70.59 ns |  0.86 |    0.06 |    1 | 0.0038 | 0.0019 |     392 B |        0.92 |
| &#39;Get expired assessments&#39;                            | 961.9 ns |   335.3 ns | 18.38 ns |  0.96 |    0.02 |    1 | 0.0038 | 0.0029 |     400 B |        0.94 |
| &#39;Get all assessments&#39;                                | 933.6 ns |   447.6 ns | 24.53 ns |  0.94 |    0.02 |    1 | 0.0038 | 0.0029 |     400 B |        0.94 |
