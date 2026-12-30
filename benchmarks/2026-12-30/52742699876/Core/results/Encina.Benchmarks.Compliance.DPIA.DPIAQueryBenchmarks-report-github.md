```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.37GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                               | Mean     | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------------- |---------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Get assessment by ID&#39;                               | 956.4 ns | 526.1 ns | 28.84 ns |  1.00 |    0.00 |    1 | 0.0248 | 0.0229 |     424 B |        1.00 |
| &#39;Get assessment by request type (pipeline hot-path)&#39; | 838.4 ns | 217.2 ns | 11.91 ns |  0.88 |    0.03 |    1 | 0.0229 | 0.0219 |     408 B |        0.96 |
| &#39;Get expired assessments&#39;                            | 759.6 ns | 361.8 ns | 19.83 ns |  0.79 |    0.03 |    1 | 0.0229 | 0.0219 |     400 B |        0.94 |
| &#39;Get all assessments&#39;                                | 738.5 ns | 210.0 ns | 11.51 ns |  0.77 |    0.02 |    1 | 0.0229 | 0.0219 |     400 B |        0.94 |
