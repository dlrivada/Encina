```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                   | Mean     | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------- |---------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Create assessment (fast path)&#39;          | 987.6 ns | 29.07 ns | 40.75 ns |  1.00 |    0.00 |    3 | 0.0248 | 0.0229 |     464 B |        1.00 |
| &#39;Evaluate assessment (risk engine)&#39;      | 930.3 ns | 17.05 ns | 25.00 ns |  0.94 |    0.05 |    3 | 0.0257 | 0.0248 |     448 B |        0.97 |
| &#39;RequiresDPIA check (pipeline hot-path)&#39; | 644.4 ns | 21.04 ns | 31.49 ns |  0.65 |    0.04 |    1 | 0.0191 | 0.0181 |     336 B |        0.72 |
| &#39;Request DPO consultation&#39;               | 871.9 ns | 18.95 ns | 28.37 ns |  0.88 |    0.05 |    2 | 0.0257 | 0.0248 |     448 B |        0.97 |
