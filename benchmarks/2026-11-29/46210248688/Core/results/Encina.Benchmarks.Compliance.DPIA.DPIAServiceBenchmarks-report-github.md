```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                   | Mean       | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------- |-----------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Create assessment (fast path)&#39;          | 1,048.2 ns |  30.96 ns |  46.35 ns |  1.00 |    0.06 |    2 | 0.0038 | 0.0019 |     464 B |        1.00 |
| &#39;Evaluate assessment (risk engine)&#39;      | 1,124.8 ns | 126.91 ns | 186.03 ns |  1.08 |    0.18 |    2 | 0.0038 | 0.0019 |     464 B |        1.00 |
| &#39;RequiresDPIA check (pipeline hot-path)&#39; |   905.6 ns |  38.36 ns |  57.41 ns |  0.87 |    0.07 |    1 | 0.0038 | 0.0029 |     336 B |        0.72 |
| &#39;Request DPO consultation&#39;               | 1,278.9 ns |  53.27 ns |  78.08 ns |  1.22 |    0.09 |    2 | 0.0048 | 0.0038 |     448 B |        0.97 |
