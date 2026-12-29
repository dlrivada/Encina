```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.14GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.4 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |    95.27 ns |    29.283 ns |   1.605 ns |  0.88 |    0.02 |    1 | 0.0037 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    80.08 ns |     9.933 ns |   0.544 ns |  0.74 |    0.01 |    1 | 0.0019 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,119.71 ns |    95.262 ns |   5.222 ns | 19.67 |    0.25 |    2 | 0.0267 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,133.71 ns | 2,594.875 ns | 142.234 ns | 19.80 |    1.17 |    2 | 0.0076 | 0.0038 |     832 B |        2.48 |
| GetExistingKey         | 12          |   107.76 ns |    29.056 ns |   1.593 ns |  1.00 |    0.00 |    1 | 0.0039 |      - |     336 B |        1.00 |
