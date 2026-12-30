```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.31GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.633 ns |  2.588 ns | 0.1418 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes      | 43.763 ns | 16.009 ns | 0.8775 ns |  6.60 |    0.17 | 0.0036 |     304 B |       12.67 |
| ToBytes        | 39.374 ns | 12.990 ns | 0.7120 ns |  5.94 |    0.14 | 0.0018 |     152 B |        6.33 |
