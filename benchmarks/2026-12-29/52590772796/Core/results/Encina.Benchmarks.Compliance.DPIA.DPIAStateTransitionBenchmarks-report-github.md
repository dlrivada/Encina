```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.54GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Approve assessment&#39; | 1,838.2 ns |   261.7 ns | 14.34 ns |  1.00 |    0.00 |    3 | 0.0095 | 0.0076 |     944 B |        1.00 |
| &#39;Reject assessment&#39;  |   865.5 ns | 1,428.8 ns | 78.32 ns |  0.47 |    0.04 |    1 | 0.0038 | 0.0019 |     368 B |        0.39 |
| &#39;Request revision&#39;   | 1,060.6 ns |   303.9 ns | 16.66 ns |  0.58 |    0.01 |    2 | 0.0038 | 0.0029 |     384 B |        0.41 |
| &#39;Expire assessment&#39;  |   803.8 ns | 1,718.0 ns | 94.17 ns |  0.44 |    0.04 |    1 | 0.0038 | 0.0029 |     368 B |        0.39 |
