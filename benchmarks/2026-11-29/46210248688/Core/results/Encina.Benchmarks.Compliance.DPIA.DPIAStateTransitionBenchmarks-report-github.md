```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.49GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method               | Mean       | Error    | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |-----------:|---------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Approve assessment&#39; | 1,560.3 ns | 71.23 ns | 106.62 ns |  1.00 |    0.10 |    3 | 0.0553 | 0.0267 |     976 B |        1.00 |
| &#39;Reject assessment&#39;  |   821.7 ns | 24.13 ns |  36.12 ns |  0.53 |    0.04 |    2 | 0.0219 | 0.0210 |     384 B |        0.39 |
| &#39;Request revision&#39;   |   804.4 ns | 28.37 ns |  42.47 ns |  0.52 |    0.04 |    2 | 0.0219 | 0.0210 |     384 B |        0.39 |
| &#39;Expire assessment&#39;  |   715.9 ns | 26.58 ns |  39.78 ns |  0.46 |    0.04 |    1 | 0.0210 | 0.0200 |     368 B |        0.38 |
