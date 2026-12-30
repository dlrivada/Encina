```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.4 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error    | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|---------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.987 ns | 1.540 ns | 0.0844 ns |  1.00 |    0.00 | 0.0010 |      24 B |        1.00 |
| FromBytes      | 58.752 ns | 9.596 ns | 0.5260 ns |  7.36 |    0.09 | 0.0120 |     304 B |       12.67 |
| ToBytes        | 51.817 ns | 9.877 ns | 0.5414 ns |  6.49 |    0.08 | 0.0060 |     152 B |        6.33 |
