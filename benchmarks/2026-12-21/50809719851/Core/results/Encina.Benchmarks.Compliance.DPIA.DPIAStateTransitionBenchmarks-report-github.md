```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.83GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Approve assessment&#39; | 1,741.4 ns | 563.0 ns | 30.86 ns |  1.00 |    0.00 |    2 | 0.0553 | 0.0286 |     944 B |        1.00 |
| &#39;Reject assessment&#39;  |   894.3 ns | 425.2 ns | 23.31 ns |  0.51 |    0.01 |    1 | 0.0219 | 0.0210 |     384 B |        0.41 |
| &#39;Request revision&#39;   |   865.9 ns | 268.2 ns | 14.70 ns |  0.50 |    0.01 |    1 | 0.0219 | 0.0210 |     384 B |        0.41 |
| &#39;Expire assessment&#39;  |   774.5 ns | 569.9 ns | 31.24 ns |  0.44 |    0.02 |    1 | 0.0210 | 0.0200 |     368 B |        0.39 |
