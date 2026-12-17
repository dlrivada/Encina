```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.025 ns | 10.904 ns | 0.5977 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes      | 40.413 ns | 13.415 ns | 0.7353 ns |  5.78 |    0.42 | 0.0036 |     304 B |       12.67 |
| ToBytes        | 34.980 ns |  6.060 ns | 0.3321 ns |  5.00 |    0.35 | 0.0018 |     152 B |        6.33 |
