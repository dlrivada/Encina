```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.77 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                               | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Get assessment by ID&#39;                               | 1,010.0 ns | 27.42 ns | 41.04 ns |  1.00 |    0.00 |    3 | 0.0248 | 0.0229 |     456 B |        1.00 |
| &#39;Get assessment by request type (pipeline hot-path)&#39; |   863.2 ns | 25.40 ns | 38.01 ns |  0.86 |    0.05 |    2 | 0.0229 | 0.0219 |     408 B |        0.89 |
| &#39;Get expired assessments&#39;                            |   797.2 ns | 16.76 ns | 25.09 ns |  0.79 |    0.04 |    1 | 0.0229 | 0.0219 |     400 B |        0.88 |
| &#39;Get all assessments&#39;                                |   781.0 ns | 22.96 ns | 33.66 ns |  0.77 |    0.05 |    1 | 0.0229 | 0.0219 |     400 B |        0.88 |
