```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error         | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|--------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   4,857.083 ns |    303.665 ns |    16.6449 ns |  1.199 |    0.01 |    2 |   0.2975 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 120,867.451 ns | 22,603.981 ns | 1,239.0005 ns | 29.825 |    0.28 |    4 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   4,628.914 ns |    240.563 ns |    13.1861 ns |  1.142 |    0.00 |    2 |   0.0687 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   7,658.853 ns |  1,562.131 ns |    85.6257 ns |  1.890 |    0.02 |    3 |   0.8850 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.622 ns |      1.493 ns |     0.0818 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,935.394 ns |     36.947 ns |     2.0252 ns |  0.971 |    0.00 |    2 |   0.0153 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 121,196.813 ns | 26,923.744 ns | 1,475.7812 ns | 29.906 |    0.33 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   8,324.772 ns |  1,470.838 ns |    80.6216 ns |  2.054 |    0.02 |    3 |   1.4648 |   0.0610 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   4,052.649 ns |    266.574 ns |    14.6118 ns |  1.000 |    0.00 |    2 |   0.0534 |        - |        - |    1504 B |        1.00 |
