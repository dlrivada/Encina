```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.37 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Approve assessment&#39; | 1,940.7 ns |   399.0 ns |  21.87 ns |  1.00 |    0.00 |    2 | 0.0095 | 0.0076 |     944 B |        1.00 |
| &#39;Reject assessment&#39;  | 1,024.4 ns | 2,311.4 ns | 126.70 ns |  0.53 |    0.06 |    1 | 0.0038 | 0.0019 |     368 B |        0.39 |
| &#39;Request revision&#39;   |   930.3 ns | 1,597.4 ns |  87.56 ns |  0.48 |    0.04 |    1 | 0.0038 | 0.0029 |     384 B |        0.41 |
| &#39;Expire assessment&#39;  |   979.4 ns |   674.4 ns |  36.97 ns |  0.50 |    0.02 |    1 | 0.0038 | 0.0029 |     368 B |        0.39 |
