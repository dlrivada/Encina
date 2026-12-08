```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.76 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.495 ns |  0.6907 ns | 0.0379 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 47.134 ns | 10.8158 ns | 0.5929 ns |  6.29 |    0.07 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 40.362 ns | 11.7831 ns | 0.6459 ns |  5.39 |    0.08 | 0.0091 |     152 B |        6.33 |
